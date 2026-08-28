using System.Globalization;
using Iyzipay;
using Iyzipay.Model;
using Iyzipay.Request;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RezervEsnaf.Application.DTOs.Payments;
using RezervEsnaf.Application.Interfaces.Payments;
using RezervEsnaf.Domain.Entities;
using RezervEsnaf.Domain.Enums;
using RezervEsnaf.Infrastructure.Persistence;

namespace RezervEsnaf.Infrastructure.Payments.Iyzico;

public sealed class IyzicoPaymentGateway : IPaymentGateway
{
    private const string SafeError = "Payment could not be processed. Please try again.";
    private readonly AppDbContext _context;
    private readonly IyzicoSettings _settings;
    private readonly ILogger<IyzicoPaymentGateway> _logger;

    public IyzicoPaymentGateway(
        AppDbContext context,
        IOptions<IyzicoSettings> settings,
        ILogger<IyzicoPaymentGateway> logger)
    {
        _context = context;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<PaymentInitializationResultDto> InitializePaymentAsync(
        int reservationId,
        string userId,
        string callbackUrl,
        string buyerIp,
        CancellationToken cancellationToken = default)
    {
        EnsureConfigured();

        var reservation = await _context.Reservations
            .Include(item => item.User)
            .Include(item => item.Payments)
            .Include(item => item.ReservationRooms)
                .ThenInclude(item => item.Room)
            .SingleOrDefaultAsync(item => item.Id == reservationId, cancellationToken);

        if (reservation is null || reservation.UserId != userId)
        {
            return Failure("Reservation was not found.");
        }

        if (reservation.Status != ReservationStatus.Pending
            || reservation.CheckInDate.Date <= DateTime.Today
            || reservation.PaymentExpiresAt <= DateTime.UtcNow
            || reservation.Payments.Any(item => item.Status == PaymentStatus.Successful)
            || reservation.TotalPrice <= 0)
        {
            return Failure("This reservation is not available for payment.");
        }

        var nightCount = (reservation.CheckOutDate.Date - reservation.CheckInDate.Date).Days;
        var basketTotal = reservation.ReservationRooms.Sum(item => item.PricePerNight * nightCount);
        if (basketTotal != reservation.TotalPrice)
        {
            _logger.LogError("Reservation {ReservationId} has an inconsistent stored payment total.", reservation.Id);
            return Failure(SafeError);
        }

        var conversationId = $"RES-{reservation.Id}-{Guid.NewGuid():N}";
        var payment = new RezervEsnaf.Domain.Entities.Payment
        {
            ReservationId = reservation.Id,
            Amount = reservation.TotalPrice,
            Status = PaymentStatus.Pending,
            ConversationId = conversationId,
            PaymentDate = DateTime.UtcNow
        };
        _context.Payments.Add(payment);
        await _context.SaveChangesAsync(cancellationToken);

        try
        {
            var request = CreateInitializeRequest(
                reservation,
                callbackUrl,
                buyerIp,
                conversationId,
                nightCount);
            cancellationToken.ThrowIfCancellationRequested();
            var response = await CheckoutFormInitialize.Create(request, CreateOptions());

            if (!string.Equals(response.Status, Status.SUCCESS.ToString(), StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(response.Token)
                || string.IsNullOrWhiteSpace(response.CheckoutFormContent))
            {
                payment.Status = PaymentStatus.Failed;
                payment.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);
                _logger.LogWarning(
                    "Iyzico initialization failed for reservation {ReservationId}. Code: {ErrorCode}, Message: {ErrorMessage}",
                    reservation.Id,
                    response.ErrorCode,
                    response.ErrorMessage);
                return Failure(SafeError);
            }

            payment.Token = response.Token;
            payment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return new PaymentInitializationResultDto
            {
                IsSuccess = true,
                Token = response.Token,
                CheckoutFormContent = response.CheckoutFormContent,
                Reservation = ToSummary(reservation)
            };
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            payment.Status = PaymentStatus.Failed;
            payment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(CancellationToken.None);
            _logger.LogError(exception, "Iyzico initialization threw for reservation {ReservationId}.", reservation.Id);
            return Failure(SafeError);
        }
    }

    public async Task<PaymentVerificationResultDto> VerifyPaymentAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        EnsureConfigured();
        if (string.IsNullOrWhiteSpace(token))
        {
            return VerificationFailure();
        }

        var payment = await _context.Payments
            .Include(item => item.Reservation)
            .SingleOrDefaultAsync(item => item.Token == token, cancellationToken);
        if (payment is null)
        {
            _logger.LogWarning("Iyzico callback supplied an unknown token.");
            return VerificationFailure();
        }

        if (payment.Status == PaymentStatus.Successful)
        {
            return VerificationSuccess(payment.Reservation);
        }

        CheckoutForm response;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            response = await CheckoutForm.Retrieve(
                new RetrieveCheckoutFormRequest
                {
                    Token = token,
                    ConversationId = payment.ConversationId,
                    Locale = Locale.TR.ToString()
                },
                CreateOptions());
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Iyzico retrieval threw for payment {PaymentId}.", payment.Id);
            return VerificationFailure();
        }

        var verified = string.Equals(response.Status, Status.SUCCESS.ToString(), StringComparison.OrdinalIgnoreCase)
            && string.Equals(response.PaymentStatus, "SUCCESS", StringComparison.OrdinalIgnoreCase)
            && string.Equals(response.ConversationId, payment.ConversationId, StringComparison.Ordinal)
            && ParseAmount(response.Price) == payment.Amount
            && payment.Amount == payment.Reservation.TotalPrice
            && payment.Reservation.Status == ReservationStatus.Pending
            && payment.Reservation.PaymentExpiresAt > DateTime.UtcNow;

        await using var transaction = await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

        await _context.Entry(payment).ReloadAsync(cancellationToken);
        await _context.Entry(payment.Reservation).ReloadAsync(cancellationToken);

        if (payment.Status == PaymentStatus.Successful)
        {
            await transaction.CommitAsync(cancellationToken);
            return VerificationSuccess(payment.Reservation);
        }

        if (!verified || payment.Reservation.Status == ReservationStatus.Cancelled)
        {
            payment.Status = PaymentStatus.Failed;
            payment.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            _logger.LogWarning(
                "Iyzico payment verification failed for payment {PaymentId}. Code: {ErrorCode}, Message: {ErrorMessage}",
                payment.Id,
                response.ErrorCode,
                response.ErrorMessage);
            return VerificationFailure(payment.Reservation.Id, payment.Reservation.ReservationCode);
        }

        if (await _context.Payments.AnyAsync(
                item => item.ReservationId == payment.ReservationId
                    && item.Status == PaymentStatus.Successful
                    && item.Id != payment.Id,
                cancellationToken))
        {
            payment.Status = PaymentStatus.Failed;
            payment.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            payment.Status = PaymentStatus.Successful;
            payment.TransactionNumber = response.PaymentId ?? string.Empty;
            payment.PaymentDate = DateTime.UtcNow;
            payment.UpdatedAt = DateTime.UtcNow;
            payment.Reservation.Status = ReservationStatus.Confirmed;
            payment.Reservation.PaymentExpiresAt = null;
            payment.Reservation.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return payment.Status == PaymentStatus.Successful
            ? VerificationSuccess(payment.Reservation)
            : VerificationFailure(payment.Reservation.Id, payment.Reservation.ReservationCode);
    }

    private CreateCheckoutFormInitializeRequest CreateInitializeRequest(
        Reservations reservation,
        string callbackUrl,
        string buyerIp,
        string conversationId,
        int nightCount)
    {
        var contactName = $"{reservation.User.FirstName} {reservation.User.LastName}".Trim();
        var address = new Address
        {
            ContactName = contactName,
            City = "Bursa",
            Country = "Turkey",
            Description = "Aurelia Hotel, Osmangazi, Bursa",
            ZipCode = "16000"
        };

        return new CreateCheckoutFormInitializeRequest
        {
            Locale = Locale.TR.ToString(),
            ConversationId = conversationId,
            Price = FormatAmount(reservation.TotalPrice),
            PaidPrice = FormatAmount(reservation.TotalPrice),
            Currency = Currency.TRY.ToString(),
            BasketId = reservation.ReservationCode,
            PaymentGroup = PaymentGroup.PRODUCT.ToString(),
            CallbackUrl = callbackUrl,
            EnabledInstallments = [1],
            Buyer = new Buyer
            {
                Id = reservation.UserId,
                Name = reservation.User.FirstName,
                Surname = reservation.User.LastName,
                GsmNumber = NormalizePhone(reservation.User.PhoneNumber),
                Email = reservation.User.Email ?? "sandbox@aurelia.example",
                IdentityNumber = "11111111111",
                RegistrationAddress = address.Description,
                Ip = string.IsNullOrWhiteSpace(buyerIp) ? "127.0.0.1" : buyerIp,
                City = address.City,
                Country = address.Country,
                ZipCode = address.ZipCode
            },
            ShippingAddress = address,
            BillingAddress = address,
            BasketItems = reservation.ReservationRooms.Select(item => new BasketItem
            {
                Id = item.RoomId.ToString(CultureInfo.InvariantCulture),
                Name = $"{item.Room.Name} - {nightCount} night(s)",
                Category1 = "Hotel",
                Category2 = "Accommodation",
                ItemType = BasketItemType.VIRTUAL.ToString(),
                Price = FormatAmount(item.PricePerNight * nightCount)
            }).ToList()
        };
    }

    private Iyzipay.Options CreateOptions() => new()
    {
        ApiKey = _settings.ApiKey,
        SecretKey = _settings.SecretKey,
        BaseUrl = _settings.BaseUrl
    };

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey)
            || string.IsNullOrWhiteSpace(_settings.SecretKey)
            || !Uri.TryCreate(_settings.BaseUrl, UriKind.Absolute, out var baseUri)
            || baseUri.Scheme != Uri.UriSchemeHttps
            || !string.Equals(baseUri.Host, "sandbox-api.iyzipay.com", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Iyzico Sandbox configuration is missing or invalid.");
        }
    }

    private static string FormatAmount(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    private static decimal? ParseAmount(string? amount) =>
        decimal.TryParse(amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

    private static string NormalizePhone(string? phone)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.StartsWith("90") && digits.Length == 12) return $"+{digits}";
        if (digits.StartsWith('0') && digits.Length == 11) return $"+9{digits}";
        if (digits.Length == 10) return $"+90{digits}";
        return "+905350000000";
    }

    private static PaymentReservationSummaryDto ToSummary(Reservations reservation) => new()
    {
        ReservationId = reservation.Id,
        ReservationCode = reservation.ReservationCode,
        CheckInDate = reservation.CheckInDate,
        CheckOutDate = reservation.CheckOutDate,
        TotalPrice = reservation.TotalPrice,
        Rooms = reservation.ReservationRooms.Select(item => item.Room.Name).ToList()
    };

    private static PaymentInitializationResultDto Failure(string message) => new()
    {
        ErrorMessage = message
    };

    private static PaymentVerificationResultDto VerificationSuccess(Reservations reservation) => new()
    {
        IsSuccess = true,
        ReservationId = reservation.Id,
        ReservationCode = reservation.ReservationCode
    };

    private static PaymentVerificationResultDto VerificationFailure(int? id = null, string? code = null) => new()
    {
        ReservationId = id,
        ReservationCode = code,
        ErrorMessage = SafeError
    };
}
