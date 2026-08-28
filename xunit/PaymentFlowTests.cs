using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RezervEsnaf.Application.DTOs.Payments;
using RezervEsnaf.Application.Interfaces.Payments;
using RezervEsnaf.Controllers;
using RezervEsnaf.Domain.Entities;
using RezervEsnaf.Domain.Enums;
using RezervEsnaf.Infrastructure.Payments.Iyzico;
using RezervEsnaf.Infrastructure.Persistence;
using RezervEsnaf.Localization;
using Xunit;

namespace RezervEsnaf.Tests;

public sealed class PaymentFlowTests
{
    [Fact]
    public async Task InitializePayment_OtherUsersReservation_IsRejectedBeforeProviderCall()
    {
        await using var context = CreateContext();
        var reservation = CreateReservation("owner", 1000m);
        context.Add(reservation);
        await context.SaveChangesAsync();
        var gateway = CreateGateway(context);

        var result = await gateway.InitializePaymentAsync(
            reservation.Id, "attacker", "https://localhost/callback", "127.0.0.1");

        Assert.False(result.IsSuccess);
        Assert.Empty(context.Payments);
    }

    [Fact]
    public async Task InitializePayment_AlreadyPaidReservation_DoesNotCreateSecondPayment()
    {
        await using var context = CreateContext();
        var reservation = CreateReservation("owner", 1000m);
        reservation.Status = ReservationStatus.Confirmed;
        reservation.Payments.Add(new Payment
        {
            Amount = 1000m,
            Status = PaymentStatus.Successful,
            PaymentDate = DateTime.UtcNow,
            Token = "paid-token",
            ConversationId = "paid-conversation"
        });
        context.Add(reservation);
        await context.SaveChangesAsync();
        var gateway = CreateGateway(context);

        var result = await gateway.InitializePaymentAsync(
            reservation.Id, "owner", "https://localhost/callback", "127.0.0.1");

        Assert.False(result.IsSuccess);
        Assert.Single(context.Payments);
    }

    [Fact]
    public async Task InitializePayment_StoredTotalsDoNotMatch_IsRejected()
    {
        await using var context = CreateContext();
        var reservation = CreateReservation("owner", 999m);
        context.Add(reservation);
        await context.SaveChangesAsync();
        var gateway = CreateGateway(context);

        var result = await gateway.InitializePaymentAsync(
            reservation.Id, "owner", "https://localhost/callback", "127.0.0.1");

        Assert.False(result.IsSuccess);
        Assert.Empty(context.Payments);
    }

    [Fact]
    public void PaymentInterface_DoesNotAcceptClientAmount()
    {
        var method = typeof(IPaymentGateway).GetMethod(nameof(IPaymentGateway.InitializePaymentAsync));

        Assert.NotNull(method);
        Assert.DoesNotContain(method!.GetParameters(), parameter =>
            parameter.ParameterType == typeof(decimal)
            || parameter.Name!.Contains("amount", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Callback_RepeatedProviderResult_RemainsSuccessful()
    {
        var gateway = new IdempotentFakeGateway();
        var controller = new PaymentController(gateway, new TestLocalizer());
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        controller.TempData = new TempDataDictionary(
            controller.HttpContext,
            new TestTempDataProvider());

        await controller.Callback("same-token", CancellationToken.None);
        await controller.Callback("same-token", CancellationToken.None);

        Assert.Equal(2, gateway.VerifyCalls);
        Assert.True(gateway.Successful);
    }

    [Fact]
    public async Task VerifyPayment_AlreadySuccessfulPayment_IsIdempotent()
    {
        await using var context = CreateContext();
        var reservation = CreateReservation("owner", 1000m);
        reservation.Status = ReservationStatus.Confirmed;
        reservation.PaymentExpiresAt = null;
        reservation.Payments.Add(new Payment
        {
            Amount = 1000m,
            Status = PaymentStatus.Successful,
            PaymentDate = DateTime.UtcNow,
            Token = "successful-token",
            ConversationId = "successful-conversation",
            TransactionNumber = "sandbox-payment-id"
        });
        context.Add(reservation);
        await context.SaveChangesAsync();
        var gateway = CreateGateway(context);

        var first = await gateway.VerifyPaymentAsync("successful-token");
        var second = await gateway.VerifyPaymentAsync("successful-token");

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Single(context.Payments.Where(item => item.Status == PaymentStatus.Successful));
    }

    [Fact]
    public async Task Callback_FailedProviderResult_RemainsFailed()
    {
        var gateway = new IdempotentFakeGateway { Successful = false };
        var controller = new PaymentController(gateway, new TestLocalizer());
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        controller.TempData = new TempDataDictionary(controller.HttpContext, new TestTempDataProvider());

        await controller.Callback("failed-token", CancellationToken.None);

        Assert.False((bool)controller.TempData["PaymentSucceeded"]!);
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        var context = new AppDbContext(options);
        return context;
    }

    private static IyzicoPaymentGateway CreateGateway(AppDbContext context) => new(
        context,
        Options.Create(new IyzicoSettings
        {
            ApiKey = "sandbox-test-key",
            SecretKey = "sandbox-test-secret",
            BaseUrl = "https://sandbox-api.iyzipay.com"
        }),
        NullLogger<IyzicoPaymentGateway>.Instance);

    private static Reservations CreateReservation(string userId, decimal total) => new()
    {
        UserId = userId,
        User = new AppUser
        {
            Id = userId,
            UserName = $"{userId}@example.test",
            Email = $"{userId}@example.test",
            FirstName = "Test",
            LastName = "User"
        },
        CheckInDate = DateTime.Today.AddDays(2),
        CheckOutDate = DateTime.Today.AddDays(3),
        GuestCount = 1,
        TotalPrice = total,
        Status = ReservationStatus.Pending,
        PaymentExpiresAt = DateTime.UtcNow.AddMinutes(30),
        ReservationCode = $"TEST-{Guid.NewGuid():N}",
        ReservationRooms =
        [
            new ReservationRoom
            {
                PricePerNight = 1000m,
                Room = new Room
                {
                    Name = "Test Room",
                    RoomNumber = Guid.NewGuid().ToString("N"),
                    Description = "Test",
                    NewPrice = 1000m,
                    RoomType = new RoomType
                    {
                        Name = "Suite",
                        Description = "Test",
                        ImageName = "test.jpg"
                    }
                }
            }
        ]
    };

    private sealed class IdempotentFakeGateway : IPaymentGateway
    {
        public int VerifyCalls { get; private set; }
        public bool Successful { get; set; } = true;

        public Task<PaymentInitializationResultDto> InitializePaymentAsync(
            int reservationId, string userId, string callbackUrl, string buyerIp,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<PaymentVerificationResultDto> VerifyPaymentAsync(
            string token, CancellationToken cancellationToken = default)
        {
            VerifyCalls++;
            return Task.FromResult(new PaymentVerificationResultDto { IsSuccess = Successful });
        }
    }

    private sealed class TestLocalizer : IStringLocalizer<SharedResource>
    {
        public LocalizedString this[string name] => new(name, name);
        public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments));
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        private Dictionary<string, object> _values = [];
        public IDictionary<string, object> LoadTempData(HttpContext context) => _values;
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) =>
            _values = new Dictionary<string, object>(values);
    }
}
