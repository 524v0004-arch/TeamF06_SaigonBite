using Microsoft.Data.SqlClient;
using OFDH.Domain;

namespace OFDH.DataAccess;

public class PaymentDA
{
    private readonly Db _db;
    public PaymentDA(Db db) { _db = db; }

    public Payment? FindByOrder(int orderId)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand(
            "SELECT PaymentId, OrderId, Method, Status, Amount FROM Payment WHERE OrderId = @id", con);
        cmd.Parameters.AddWithValue("@id", orderId);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Payment
        {
            PaymentId = r.GetInt32(0),
            OrderId = r.GetInt32(1),
            Method = Enum.Parse<PaymentMethod>(r.GetString(2)),
            Status = Enum.Parse<PaymentStatus>(r.GetString(3)),
            Amount = r.GetDecimal(4)
        };
    }

    public void Update(Payment p)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand("UPDATE Payment SET Status = @s WHERE PaymentId = @id", con);
        cmd.Parameters.AddWithValue("@s", p.Status.ToString());
        cmd.Parameters.AddWithValue("@id", p.PaymentId);
        cmd.ExecuteNonQuery();
    }
}
