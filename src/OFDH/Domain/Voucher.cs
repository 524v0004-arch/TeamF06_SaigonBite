namespace OFDH.Domain;

// UC1 voucher (A-13). Returns a reason text when the voucher cannot be used (exception 6a).
public class Voucher
{
    public string Code { get; set; } = "";
    public VoucherKind Kind { get; set; }
    public decimal Value { get; set; }
    public decimal MinOrder { get; set; }
    public DateOnly ExpiryDate { get; set; }

    public string? CheckValid(decimal subtotal, DateOnly today)
    {
        if (ExpiryDate < today) return $"Voucher {Code} has expired.";
        if (subtotal < MinOrder) return $"Voucher {Code} needs a minimum order of {MinOrder:N0} VND.";
        return null;
    }

    public decimal DiscountFor(decimal subtotal)
    {
        decimal d = Kind == VoucherKind.Percent
            ? Math.Round(subtotal * Value / 100m, 0, MidpointRounding.AwayFromZero)
            : Value;
        return Math.Min(d, subtotal);
    }
}
