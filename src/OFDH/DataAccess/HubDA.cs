using Microsoft.Data.SqlClient;
using OFDH.Domain;

namespace OFDH.DataAccess;

public class HubDA
{
    private readonly Db _db;
    public HubDA(Db db) { _db = db; }

    public Hub? FindById(int hubId)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand("SELECT HubId, Name, Capacity FROM Hub WHERE HubId = @id", con);
        cmd.Parameters.AddWithValue("@id", hubId);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Hub { HubId = r.GetInt32(0), Name = r.GetString(1), Capacity = r.GetInt32(2) };
    }

    public List<Hub> FindAll()
    {
        var list = new List<Hub>();
        using var con = _db.Open();
        using var cmd = new SqlCommand("SELECT HubId, Name, Capacity FROM Hub ORDER BY HubId", con);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Hub { HubId = r.GetInt32(0), Name = r.GetString(1), Capacity = r.GetInt32(2) });
        return list;
    }

    // Active orders = Confirmed or Preparing (view vw_HubLoad, A-04)
    public int CountActiveOrders(int hubId)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand("SELECT ActiveOrders FROM vw_HubLoad WHERE HubId = @id", con);
        cmd.Parameters.AddWithValue("@id", hubId);
        var value = cmd.ExecuteScalar();
        return value == null ? 0 : Convert.ToInt32(value);
    }

    // UC1: hubs within maxKm of the address, with their current load (A-03, A-04, A-07)
    public List<Hub> FindInRange(DeliveryAddress a, double maxKm)
    {
        var list = new List<Hub>();
        using var con = _db.Open();
        using var cmd = new SqlCommand(
            "SELECT h.HubId, h.Name, h.Capacity, h.Latitude, h.Longitude, l.ActiveOrders " +
            "FROM Hub h JOIN vw_HubLoad l ON l.HubId = h.HubId ORDER BY h.HubId", con);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var h = new Hub
            {
                HubId = r.GetInt32(0), Name = r.GetString(1), Capacity = r.GetInt32(2),
                Latitude = r.GetDouble(3), Longitude = r.GetDouble(4), ActiveOrders = r.GetInt32(5)
            };
            if (Math.Round(h.DistanceTo(a), 2) <= maxKm) list.Add(h);
        }
        return list;
    }
}
