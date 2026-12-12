namespace OFDH.DataAccess;

// External actor "Payment gateway" (A-06): simulated, no real card integration.
public interface IPaymentGateway
{
    bool Refund(int paymentId, decimal amount);
}

public class SimulatedPaymentGateway : IPaymentGateway
{
    private readonly bool _refundFails;

    // Set "Gateway": { "RefundFails": true } in appsettings.json to test the RefundPending path.
    public SimulatedPaymentGateway(IConfiguration config)
    {
        _refundFails = config.GetValue<bool>("Gateway:RefundFails");
    }

    public bool Refund(int paymentId, decimal amount) => !_refundFails;
}
