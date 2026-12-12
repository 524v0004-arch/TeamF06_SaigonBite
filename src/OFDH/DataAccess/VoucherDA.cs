using Microsoft.Data.SqlClient;
using OFDH.Domain;

namespace OFDH.DataAccess;

// UC1 data access for Voucher (seeded, A-13) - author 524V0004
public class VoucherDA
{
    private readonly Db _db;
    public VoucherDA(Db db) { _db = db; }

    public Voucher? FindByCode(string code)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand("SELECT Code, Kind, Value, MinOrder, ExpiryDate FROM Voucher WHERE Code = @c", con);
        cmd.Parameters.AddWithValue("@c", code);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Voucher
        {
            Code = r.GetString(0),
            Kind = Enum.Parse<VoucherKind>(r.GetString(1)),
            Value = r.GetDecimal(2),
            MinOrder = r.GetDecimal(3),
            ExpiryDate = DateOnly.FromDateTime(r.GetDateTime(4))
        };
    }
}
