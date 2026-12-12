using Microsoft.Data.SqlClient;
using OFDH.Domain;

namespace OFDH.DataAccess;

// UC3 data access for MenuItem - author 524V0004
public class MenuItemDA
{
    private readonly Db _db;
    public MenuItemDA(Db db) { _db = db; }

    private const string Columns = "ItemId, BrandId, NameVi, NameEn, Price, IsAvailable, Status";

    private static MenuItem Read(SqlDataReader r) => new()
    {
        ItemId = r.GetInt32(0),
        BrandId = r.GetInt32(1),
        NameVi = r.GetString(2),
        NameEn = r.GetString(3),
        Price = r.GetDecimal(4),
        IsAvailable = r.GetBoolean(5),
        Status = Enum.Parse<EntityStatus>(r.GetString(6))
    };

    public List<MenuItem> FindByBrand(int brandId)
    {
        var list = new List<MenuItem>();
        using var con = _db.Open();
        using var cmd = new SqlCommand($"SELECT {Columns} FROM MenuItem WHERE BrandId = @b ORDER BY ItemId", con);
        cmd.Parameters.AddWithValue("@b", brandId);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Read(r));
        return list;
    }

    public MenuItem? FindById(int id)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand($"SELECT {Columns} FROM MenuItem WHERE ItemId = @id", con);
        cmd.Parameters.AddWithValue("@id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Read(r) : null;
    }

    // Duplicate check inside one brand (exception 4a). The database also has UNIQUE (BrandId, NameEn).
    public bool ExistsName(int brandId, string nameEn)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand("SELECT COUNT(*) FROM MenuItem WHERE BrandId = @b AND NameEn = @n", con);
        cmd.Parameters.AddWithValue("@b", brandId);
        cmd.Parameters.AddWithValue("@n", nameEn);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int Insert(MenuItem m)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand(
            "INSERT INTO MenuItem(BrandId, NameVi, NameEn, Price, IsAvailable, Status) OUTPUT INSERTED.ItemId " +
            "VALUES (@b, @vi, @en, @p, @a, 'Active')", con);
        cmd.Parameters.AddWithValue("@b", m.BrandId);
        cmd.Parameters.AddWithValue("@vi", m.NameVi);
        cmd.Parameters.AddWithValue("@en", m.NameEn);
        cmd.Parameters.AddWithValue("@p", m.Price);
        cmd.Parameters.AddWithValue("@a", m.IsAvailable);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(MenuItem m)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand(
            "UPDATE MenuItem SET NameVi = @vi, NameEn = @en, Price = @p, IsAvailable = @a, Status = @s, UpdatedAt = SYSDATETIME() " +
            "WHERE ItemId = @id", con);
        cmd.Parameters.AddWithValue("@vi", m.NameVi);
        cmd.Parameters.AddWithValue("@en", m.NameEn);
        cmd.Parameters.AddWithValue("@p", m.Price);
        cmd.Parameters.AddWithValue("@a", m.IsAvailable);
        cmd.Parameters.AddWithValue("@s", m.Status.ToString());
        cmd.Parameters.AddWithValue("@id", m.ItemId);
        cmd.ExecuteNonQuery();
    }

    // UC1: items a customer can order at one hub (FR2). Brand and item Active, chain-wide flag on,
    // and not switched off for this hub (HubItemAvailability; a missing row means available, A-16).
    public List<MenuItem> FindAvailableByHub(int hubId)
    {
        var list = new List<MenuItem>();
        using var con = _db.Open();
        using var cmd = new SqlCommand(
            @"SELECT mi.ItemId, mi.BrandId, mi.NameVi, mi.NameEn, mi.Price, mi.IsAvailable, mi.Status, b.NameEn
              FROM MenuItem mi
              JOIN Brand b ON b.BrandId = mi.BrandId
              JOIN HubBrand hb ON hb.BrandId = b.BrandId AND hb.HubId = @h
              LEFT JOIN HubItemAvailability a ON a.ItemId = mi.ItemId AND a.HubId = @h
              WHERE mi.Status = 'Active' AND b.Status = 'Active' AND mi.IsAvailable = 1
                AND (a.IsAvailable IS NULL OR a.IsAvailable = 1)
              ORDER BY b.BrandId, mi.ItemId", con);
        cmd.Parameters.AddWithValue("@h", hubId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var m = Read(r);
            m.BrandName = r.GetString(7);
            list.Add(m);
        }
        return list;
    }
}
