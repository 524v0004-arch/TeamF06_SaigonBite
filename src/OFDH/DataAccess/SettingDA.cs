using System.Globalization;
using Microsoft.Data.SqlClient;
using OFDH.Domain;

namespace OFDH.DataAccess;

// Working values of the Assumption Log are read from table AppSetting, so they change without new code.
public class SettingDA
{
    private readonly Db _db;
    public SettingDA(Db db) { _db = db; }

    public PricingPolicy LoadPricingPolicy()
    {
        var p = new PricingPolicy();
        p.MaxDeliveryKm = GetDouble("MaxDeliveryKm", p.MaxDeliveryKm);
        p.BaseFee = (decimal)GetDouble("BaseDeliveryFee", (double)p.BaseFee);
        p.FreeKm = GetDouble("FreeKm", p.FreeKm);
        p.FeePerKm = (decimal)GetDouble("FeePerKmBeyondFreeKm", (double)p.FeePerKm);
        p.PeakSurcharge = (decimal)GetDouble("PeakSurcharge", (double)p.PeakSurcharge);
        return p;
    }

    public int GetInt(string key, int fallback) => (int)GetDouble(key, fallback);

    private double GetDouble(string key, double fallback)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand("SELECT SettingValue FROM AppSetting WHERE SettingKey = @k", con);
        cmd.Parameters.AddWithValue("@k", key);
        var v = cmd.ExecuteScalar() as string;
        return v != null && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : fallback;
    }
}
