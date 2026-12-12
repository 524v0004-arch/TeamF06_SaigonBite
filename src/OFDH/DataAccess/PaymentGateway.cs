namespace OFDH.DataAccess;

// External actor "Payment gateway" (A-06): simulated, no real card integration.
public interface IPaymentGateway
{
    bool Charge(decimal amount, OFDH.Domain.PaymentMethod method);   // UC1
    bool Refund(int paymentId, decimal amount);                      // UC2
}

public class SimulatedPaymentGateway : IPaymentGateway
{
    private readonly bool _refundFails;
    private readonly bool _chargeFails;

    // appsettings.json: "Gateway": { "RefundFails": true } tests the RefundPending path (UC2);
    // "ChargeFails": true tests a declined payment (UC1, exception 11a).
    public SimulatedPaymentGateway(IConfiguration config)
    {
        _refundFails = config.GetValue<bool>("Gateway:RefundFails");
        _chargeFails = config.GetValue<bool>("Gateway:ChargeFails");
    }

    public bool Charge(decimal amount, OFDH.Domain.PaymentMethod method) => !_chargeFails;
    public bool Refund(int paymentId, decimal amount) => !_refundFails;
}
