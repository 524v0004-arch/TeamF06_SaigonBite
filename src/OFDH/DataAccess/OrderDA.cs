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

    // UC1 post-conditions 1 to 5: saves address, order (Placed), lines, payment and status log in one transaction.
    // Returns the new order number. If anything fails nothing is saved (post-condition 6).
    public int Save(Order o)
    {
        using var con = _db.Open();
        using var tx = con.BeginTransaction();
        int addressId, orderId;

        using (var cmd = new SqlCommand(
            "INSERT INTO DeliveryAddress(AddressType, Street, District, Latitude, Longitude) OUTPUT INSERTED.AddressId " +
            "VALUES (@t, @s, @d, @la, @lo)", con, tx))
        {
            cmd.Parameters.AddWithValue("@t", o.Address!.Type.ToString());
            cmd.Parameters.AddWithValue("@s", o.Address.Street);
            cmd.Parameters.AddWithValue("@d", o.Address.District);
            cmd.Parameters.AddWithValue("@la", o.Address.Latitude);
            cmd.Parameters.AddWithValue("@lo", o.Address.Longitude);
            addressId = Convert.ToInt32(cmd.ExecuteScalar());
        }

        using (var cmd = new SqlCommand(
            "INSERT INTO Orders(HubId, CustomerId, AddressId, VoucherCode, PlacedAt, Status, ItemsSubtotal, DeliveryFee, Surcharge, Discount, Total, DistanceKm) " +
            "OUTPUT INSERTED.OrderId VALUES (@h, @c, @a, @v, @p, 'Placed', @sub, @fee, @sur, @disc, @tot, @km)", con, tx))
        {
            cmd.Parameters.AddWithValue("@h", o.HubId);
            cmd.Parameters.AddWithValue("@c", o.CustomerId);
            cmd.Parameters.AddWithValue("@a", addressId);
            cmd.Parameters.AddWithValue("@v", (object?)o.VoucherCode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@p", o.PlacedAt);
            cmd.Parameters.AddWithValue("@sub", o.ItemsSubtotal);
            cmd.Parameters.AddWithValue("@fee", o.DeliveryFee);
            cmd.Parameters.AddWithValue("@sur", o.Surcharge);
            cmd.Parameters.AddWithValue("@disc", o.Discount);
            cmd.Parameters.AddWithValue("@tot", o.Total);
            cmd.Parameters.AddWithValue("@km", (decimal)Math.Round(o.DistanceKm, 2));
            orderId = Convert.ToInt32(cmd.ExecuteScalar());
        }

        foreach (var line in o.Lines)
        {
            using var cmd = new SqlCommand(
                "INSERT INTO OrderLine(OrderId, ItemId, Quantity, UnitPrice) VALUES (@o, @i, @q, @u)", con, tx);
            cmd.Parameters.AddWithValue("@o", orderId);
            cmd.Parameters.AddWithValue("@i", line.ItemId);
            cmd.Parameters.AddWithValue("@q", line.Quantity);
            cmd.Parameters.AddWithValue("@u", line.UnitPrice);
            cmd.ExecuteNonQuery();
        }

        using (var cmd = new SqlCommand(
            "INSERT INTO Payment(OrderId, Method, Status, Amount) VALUES (@o, @m, @s, @a)", con, tx))
        {
            cmd.Parameters.AddWithValue("@o", orderId);
            cmd.Parameters.AddWithValue("@m", o.Payment!.Method.ToString());
            cmd.Parameters.AddWithValue("@s", o.Payment.Status.ToString());
            cmd.Parameters.AddWithValue("@a", o.Payment.Amount);
            cmd.ExecuteNonQuery();
        }

        using (var cmd = new SqlCommand(
            "INSERT INTO OrderStatusLog(OrderId, Status, ChangedAt) VALUES (@o, 'Placed', SYSDATETIME())", con, tx))
        {
            cmd.Parameters.AddWithValue("@o", orderId);
            cmd.ExecuteNonQuery();
        }

        tx.Commit();
        return orderId;
    }

    // UC1 receipt (post-condition 5)
    public Order? FindReceipt(int orderId)
    {
        using var con = _db.Open();
        Order? o;
        using (var cmd = new SqlCommand(
            @"SELECT o.OrderId, o.HubId, o.PlacedAt, o.Status, o.ItemsSubtotal, o.DeliveryFee, o.Surcharge, o.Discount,
                     o.Total, o.DistanceKm, o.VoucherCode, c.Name, a.Street + N', ' + a.District, p.Method, p.Status, h.Name
              FROM Orders o
              JOIN Customer c ON c.CustomerId = o.CustomerId
              JOIN DeliveryAddress a ON a.AddressId = o.AddressId
              JOIN Payment p ON p.OrderId = o.OrderId
              JOIN Hub h ON h.HubId = o.HubId
              WHERE o.OrderId = @id", con))
        {
            cmd.Parameters.AddWithValue("@id", orderId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            o = new Order
            {
                OrderId = r.GetInt32(0), HubId = r.GetInt32(1), PlacedAt = r.GetDateTime(2),
                Status = Enum.Parse<OrderStatus>(r.GetString(3)),
                ItemsSubtotal = r.GetDecimal(4), DeliveryFee = r.GetDecimal(5), Surcharge = r.GetDecimal(6),
                Discount = r.GetDecimal(7), Total = r.GetDecimal(8), DistanceKm = (double)r.GetDecimal(9),
                VoucherCode = r.IsDBNull(10) ? null : r.GetString(10),
                CustomerName = r.GetString(11), AddressText = r.GetString(12),
                Payment = new Payment
                {
                    OrderId = orderId,
                    Method = Enum.Parse<PaymentMethod>(r.GetString(13)),
                    Status = Enum.Parse<PaymentStatus>(r.GetString(14)),
                    Amount = r.GetDecimal(8)
                },
                HubName = r.GetString(15)
            };
        }
        using (var cmd2 = new SqlCommand(
            @"SELECT mi.NameEn, ol.Quantity, ol.UnitPrice, ol.ItemId
              FROM OrderLine ol JOIN MenuItem mi ON mi.ItemId = ol.ItemId
              WHERE ol.OrderId = @id ORDER BY ol.OrderLineId", con))
        {
            cmd2.Parameters.AddWithValue("@id", orderId);
            using var r2 = cmd2.ExecuteReader();
            while (r2.Read())
                o.Lines.Add(new OrderLine { ItemName = r2.GetString(0), Quantity = r2.GetInt32(1), UnitPrice = r2.GetDecimal(2), ItemId = r2.GetInt32(3) });
        }
        return o;
    }
}
