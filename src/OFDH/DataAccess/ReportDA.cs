using Microsoft.Data.SqlClient;
using OFDH.Domain;

namespace OFDH.DataAccess;

// UC4 data access: read-only queries (post-condition 4) - author 524V0004
public class ReportDA
{
    private readonly Db _db;
    public ReportDA(Db db) { _db = db; }

    // Orders counted as sales: not Rejected, Cancelled or Failed (A-22)
    private const string RangeSql = "o.PlacedAt >= @from AND o.PlacedAt < @to AND (@hub = 0 OR o.HubId = @hub)";
    private const string SoldSql = "o.Status NOT IN ('Rejected','Cancelled','Failed')";

    private static void Params(SqlCommand cmd, ReportCriteria c)
    {
        cmd.Parameters.AddWithValue("@from", c.FromDate.Date);
        cmd.Parameters.AddWithValue("@to", c.ToDate.Date.AddDays(1));
        cmd.Parameters.AddWithValue("@hub", c.HubId);
    }

    private List<ReportRow> Run(string sql, ReportCriteria c, Func<SqlDataReader, ReportRow> map)
    {
        var list = new List<ReportRow>();
        using var con = _db.Open();
        using var cmd = new SqlCommand(sql, con);
        Params(cmd, c);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(map(r));
        return list;
    }

    private static decimal Dec(SqlDataReader r, int i) => r.IsDBNull(i) ? 0 : Convert.ToDecimal(r.GetValue(i));

    public List<ReportRow> SalesRows(ReportCriteria c) => Run(
        $@"SELECT CAST(o.PlacedAt AS DATE), COUNT(*), SUM(o.Total) FROM Orders o
           WHERE {RangeSql} AND {SoldSql}
           GROUP BY CAST(o.PlacedAt AS DATE) ORDER BY CAST(o.PlacedAt AS DATE)", c,
        r => new ReportRow(r.GetDateTime(0).ToString("yyyy-MM-dd"), Dec(r, 1), Dec(r, 2)));

    public List<ReportRow> SalesBrandRows(ReportCriteria c) => Run(
        $@"SELECT b.NameEn, COUNT(DISTINCT o.OrderId), SUM(ol.LineTotal)
           FROM Orders o
           JOIN OrderLine ol ON ol.OrderId = o.OrderId
           JOIN MenuItem mi ON mi.ItemId = ol.ItemId
           JOIN Brand b ON b.BrandId = mi.BrandId
           WHERE {RangeSql} AND {SoldSql}
           GROUP BY b.NameEn ORDER BY SUM(ol.LineTotal) DESC", c,
        r => new ReportRow(r.GetString(0), Dec(r, 1), Dec(r, 2)));

    // Orders received per hour of the day; capacity use = orders / (days x capacity of the chosen hubs) (A-22)
    public List<ReportRow> WorkloadRows(ReportCriteria c)
    {
        decimal capacity;
        using (var con = _db.Open())
        using (var cmd = new SqlCommand("SELECT ISNULL(SUM(Capacity), 0) FROM Hub WHERE (@hub = 0 OR HubId = @hub)", con))
        {
            cmd.Parameters.AddWithValue("@hub", c.HubId);
            capacity = Convert.ToDecimal(cmd.ExecuteScalar());
        }
        decimal days = (decimal)(c.ToDate.Date - c.FromDate.Date).TotalDays + 1;
        return Run(
            $@"SELECT DATEPART(HOUR, o.PlacedAt), COUNT(*) FROM Orders o
               WHERE {RangeSql}
               GROUP BY DATEPART(HOUR, o.PlacedAt) ORDER BY DATEPART(HOUR, o.PlacedAt)", c,
            r =>
            {
                decimal orders = Dec(r, 1);
                decimal use = capacity == 0 ? 0 : Math.Round(orders * 100m / (days * capacity), 1);
                return new ReportRow($"{r.GetInt32(0):00}:00", orders, use);
            });
    }

    // Delivered and failed orders per day; average minutes from Placed to Delivered (A-09, A-12)
    public List<ReportRow> DeliveryRows(ReportCriteria c) => Run(
        $@"SELECT CAST(o.PlacedAt AS DATE),
                  SUM(CASE WHEN o.Status = 'Delivered' THEN 1 ELSE 0 END),
                  SUM(CASE WHEN o.Status = 'Failed' THEN 1 ELSE 0 END),
                  AVG(CASE WHEN o.Status = 'Delivered' AND o.DeliveredAt IS NOT NULL
                           THEN CAST(DATEDIFF(MINUTE, o.PlacedAt, o.DeliveredAt) AS FLOAT) END)
           FROM Orders o
           WHERE {RangeSql} AND o.Status IN ('Delivered','Failed')
           GROUP BY CAST(o.PlacedAt AS DATE) ORDER BY CAST(o.PlacedAt AS DATE)", c,
        r =>
        {
            decimal delivered = Dec(r, 1), failed = Dec(r, 2);
            decimal avg = Math.Round(Dec(r, 3), 1);
            decimal rate = delivered + failed == 0 ? 0 : Math.Round(failed * 100m / (delivered + failed), 1);
            return new ReportRow(r.GetDateTime(0).ToString("yyyy-MM-dd"), delivered, failed, avg, rate);
        });
}
