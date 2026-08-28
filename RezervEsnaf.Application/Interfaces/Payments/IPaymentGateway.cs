using RezervEsnaf.Application.DTOs.Payments;

namespace RezervEsnaf.Application.Interfaces.Payments;

public interface IPaymentGateway
{
    Task<PaymentInitializationResultDto> InitializePaymentAsync(
        int reservationId,
        string userId,
        string callbackUrl,
        string buyerIp,
        CancellationToken cancellationToken = default);

    Task<PaymentVerificationResultDto> VerifyPaymentAsync(
        string token,
        CancellationToken cancellationToken = default);
}
