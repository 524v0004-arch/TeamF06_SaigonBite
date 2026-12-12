using Microsoft.Data.SqlClient;
using OFDH.Domain;

namespace OFDH.DataAccess;

// UC3 data access for Brand - author 524V0004
public class BrandDA
{
    private readonly Db _db;
    public BrandDA(Db db) { _db = db; }

    private static Brand Read(SqlDataReader r) => new()
    {
        BrandId = r.GetInt32(0),
        NameVi = r.GetString(1),
        NameEn = r.GetString(2),
        Description = r.IsDBNull(3) ? null : r.GetString(3),
        Status = Enum.Parse<EntityStatus>(r.GetString(4))
    };

    public List<Brand> FindAll()
    {
        var list = new List<Brand>();
        using var con = _db.Open();
        using var cmd = new SqlCommand("SELECT BrandId, NameVi, NameEn, Description, Status FROM Brand ORDER BY BrandId", con);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Read(r));
        return list;
    }

    public Brand? FindById(int id)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand("SELECT BrandId, NameVi, NameEn, Description, Status FROM Brand WHERE BrandId = @id", con);
        cmd.Parameters.AddWithValue("@id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? Read(r) : null;
    }

    // Duplicate check (exception 4a). The database also has a UNIQUE constraint on NameEn.
    public bool ExistsName(string nameEn)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand("SELECT COUNT(*) FROM Brand WHERE NameEn = @n", con);
        cmd.Parameters.AddWithValue("@n", nameEn);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int Insert(Brand b)
    {
        using var con = _db.Open();
        using var cmd = new SqlCommand(
            "INSERT INTO Brand(NameVi, NameEn, Description, Status) OUTPUT INSERTED.BrandId VALUES (@vi, @en, @d, 'Active')", con);
        cmd.Parameters.AddWithValue("@vi", b.NameVi);
        cmd.Parameters.AddWithValue("@en", b.NameEn);
        cmd.Parameters.AddWithValue("@d", (object?)b.Description ?? DBNull.Value);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    // Saves the brand. When the brand is Archived its items are archived in the same transaction
    // (post-condition 3, A-16), so there is never an archived brand with an Active item.
    public void Update(Brand b)
    {
        using var con = _db.Open();
        using var tx = con.BeginTransaction();
        using (var cmd = new SqlCommand(
            "UPDATE Brand SET NameVi = @vi, NameEn = @en, Description = @d, Status = @s, UpdatedAt = SYSDATETIME() WHERE BrandId = @id", con, tx))
        {
            cmd.Parameters.AddWithValue("@vi", b.NameVi);
            cmd.Parameters.AddWithValue("@en", b.NameEn);
            cmd.Parameters.AddWithValue("@d", (object?)b.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@s", b.Status.ToString());
            cmd.Parameters.AddWithValue("@id", b.BrandId);
            cmd.ExecuteNonQuery();
        }
        if (b.Status == EntityStatus.Archived)
        {
            using var items = new SqlCommand(
                "UPDATE MenuItem SET Status = 'Archived', UpdatedAt = SYSDATETIME() WHERE BrandId = @id AND Status <> 'Archived'", con, tx);
            items.Parameters.AddWithValue("@id", b.BrandId);
            items.ExecuteNonQuery();
        }
        tx.Commit();
    }
}
