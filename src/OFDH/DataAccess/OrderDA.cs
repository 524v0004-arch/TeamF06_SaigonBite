using Microsoft.Data.SqlClient;
using OFDH.Domain;

namespace OFDH.DataAccess;

public class OrderDA
{
    private readonly Db _db;
    public OrderDA(Db db) { _db = db; }

    // Placed orders of one hub, oldest first (FR10)
    public List<Order> FindPlacedByHub(int hubId)
    {
        var list = new List<Order>();
        using var con = _db.Open();
        using var cmd = new SqlCommand(
            "SELECT OrderId, HubId, PlacedAt, Status, Total FROM Orders WHERE HubId = @h AND Status = 'Placed' ORDER BY PlacedAt", con);
        cmd.Parameters.AddWithValue("@h", hubId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Order
            {
                OrderId = r.GetInt32(0),
                HubId = r.GetInt32(1),
                PlacedAt = r.GetDateTime(2),
                Status = Enum.Parse<OrderStatus>(r.GetString(3)),
                Total = r.GetDecimal(4)
            });
        }
        return list;
    }

    public Order? FindById(int orderId)
    {
        using var con = _db.Open();
        Order? o;
        using (var cmd = new SqlCommand(
            @"SELECT o.OrderId, o.HubId, o.PlacedAt, o.Status, o.Total, o.RejectReason, o.RejectNote, o.ConfirmedAt,
                     c.Name, a.Street + N', ' + a.District
              FROM Orders o
              JOIN Customer c ON c.CustomerId = o.CustomerId
              JOIN DeliveryAddress a ON a.AddressId = o.AddressId
              WHERE o.OrderId = @id", con))
        {
            cmd.Parameters.AddWithValue("@id", orderId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            o = new Order
            {
                OrderId = r.GetInt32(0),
                HubId = r.GetInt32(1),
                PlacedAt = r.GetDateTime(2),
                Status = Enum.Parse<OrderStatus>(r.GetString(3)),
                Total = r.GetDecimal(4),
                RejectReason = r.IsDBNull(5) ? null : Enum.Parse<RejectReason>(r.GetString(5)),
                RejectNote = r.IsDBNull(6) ? null : r.GetString(6),
                ConfirmedAt = r.IsDBNull(7) ? null : r.GetDateTime(7),
                CustomerName = r.GetString(8),
                AddressText = r.GetString(9)
            };
        }
        using (var cmd2 = new SqlCommand(
            @"SELECT mi.NameEn, ol.Quantity, ol.UnitPrice
              FROM OrderLine ol JOIN MenuItem mi ON mi.ItemId = ol.ItemId
              WHERE ol.OrderId = @id ORDER BY ol.OrderLineId", con))
        {
            cmd2.Parameters.AddWithValue("@id", orderId);
            using var r2 = cmd2.ExecuteReader();
            while (r2.Read())
                o.Lines.Add(new OrderLine { ItemName = r2.GetString(0), Quantity = r2.GetInt32(1), UnitPrice = r2.GetDecimal(2) });
        }
        return o;
    }

    // Saves the decision of UC2. Returns false when nothing was changed, so the caller can tell the staff.
    // The WHERE clause makes sure only a Placed order changes, and a Confirm is accepted only while the
    // hub load is below capacity (post-condition 4), even if two staff click at the same moment.
    // Every status change is stored with its time (NFR5).
    public bool Update(Order o)
    {
        using var con = _db.Open();
        using var tx = con.BeginTransaction();

        var sql = "UPDATE Orders SET Status = @s, RejectReason = @rr, RejectNote = @rn, ConfirmedAt = @ca " +
                  "WHERE OrderId = @id AND Status = 'Placed'";
        if (o.Status == OrderStatus.Confirmed)
            sql += " AND (SELECT ActiveOrders FROM vw_HubLoad WHERE HubId = @hub) < (SELECT Capacity FROM Hub WHERE HubId = @hub)";

        int rows;
        using (var cmd = new SqlCommand(sql, con, tx))
        {
            cmd.Parameters.AddWithValue("@s", o.Status.ToString());
            cmd.Parameters.AddWithValue("@rr", (object?)o.RejectReason?.ToString() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@rn", (object?)o.RejectNote ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ca", (object?)o.ConfirmedAt ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@id", o.OrderId);
            cmd.Parameters.AddWithValue("@hub", o.HubId);
            rows = cmd.ExecuteNonQuery();
        }
        if (rows == 0)
        {
            tx.Rollback();
            return false;
        }

        using (var log = new SqlCommand(
            "INSERT INTO OrderStatusLog(OrderId, Status, ChangedAt) VALUES (@id, @s, SYSDATETIME())", con, tx))
        {
            log.Parameters.AddWithValue("@id", o.OrderId);
            log.Parameters.AddWithValue("@s", o.Status.ToString());
            log.ExecuteNonQuery();
        }
        tx.Commit();
        return true;
    }
}
