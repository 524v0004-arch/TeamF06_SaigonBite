using Microsoft.Data.SqlClient;

namespace OFDH.DataAccess;

public class Db
{
    private readonly string _connectionString;

    public Db(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("OFDH")
            ?? throw new InvalidOperationException("Connection string OFDH is missing in appsettings.json");
    }

    public SqlConnection Open()
    {
        var con = new SqlConnection(_connectionString);
        con.Open();
        return con;
    }
}
