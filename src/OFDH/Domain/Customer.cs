namespace OFDH.Domain;

// Customer generalisation: Local or Tourist (one table, column CustomerType)
public class Customer
{
    public int CustomerId { get; set; }
    public CustomerType Type { get; set; }
    public string Name { get; set; } = "";

    // FR5 / A-06: different online methods for locals and tourists; both can pay cash
    public List<PaymentMethod> AllowedMethods() => Type == CustomerType.Local
        ? new List<PaymentMethod> { PaymentMethod.Cash, PaymentMethod.EWallet }
        : new List<PaymentMethod> { PaymentMethod.Cash, PaymentMethod.Card };
}
