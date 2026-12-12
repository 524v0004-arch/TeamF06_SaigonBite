namespace OFDH.Domain;

// Working values from the Assumption Log (A-03, A-14), loaded from table AppSetting.
public class PricingPolicy
{
    public double MaxDeliveryKm { get; set; } = 7;
    public decimal BaseFee { get; set; } = 15000;
    public double FreeKm { get; set; } = 2;
    public decimal FeePerKm { get; set; } = 5000;
    public decimal PeakSurcharge { get; set; } = 5000;

    public decimal DeliveryFee(double km)
    {
        double extra = km > FreeKm ? km - FreeKm : 0;
        return BaseFee + Math.Round(FeePerKm * (decimal)extra, 0, MidpointRounding.AwayFromZero);
    }

    // Peak windows 11:00-13:00 and 18:00-20:00 (A-14)
    public decimal Surcharge(DateTime at)
    {
        int h = at.Hour;
        return (h >= 11 && h < 13) || (h >= 18 && h < 20) ? PeakSurcharge : 0;
    }
}
