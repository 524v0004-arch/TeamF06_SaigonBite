using Microsoft.Data.SqlClient;
using OFDH.Domain;

namespace OFDH.DataAccess;

// UC1 data access for Customer (seeded, A-08) - author 524V0004
public class CustomerDA
{
    private readonly Db _db;
    public CustomerDA(Db db) { _db = db; }

    public List<Customer> FindAll()
    {
        var list = new List<Customer>();
        using var con = _db.Open();
        using var cmd = new SqlCommand("SELECT CustomerId, CustomerType, Name FROM Customer ORDER BY CustomerId", con);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Customer { CustomerId = r.GetInt32(0), Type = Enum.Parse<CustomerType>(r.GetString(1)), Name = r.GetString(2) });
        return list;
    }

    public Customer? FindById(int id) => FindAll().FirstOrDefault(c => c.CustomerId == id);
}
