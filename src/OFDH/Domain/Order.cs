namespace OFDH.Domain;

// Order: UC1 (place) and UC2 (confirm or reject) - author 524V0004
public class Order
{
    public int OrderId { get; set; }
    public int HubId { get; set; }
    public DateTime PlacedAt { get; set; }
    public OrderStatus Status { get; set; }
    public decimal Total { get; set; }
    public OFDH.Domain.RejectReason? RejectReason { get; set; }
    public string? RejectNote { get; set; }
    public DateTime? ConfirmedAt { get; set; }

    // UC1 amounts (post-condition 2: total = items + fee + surcharge - discount)
    public int CustomerId { get; set; }
    public decimal ItemsSubtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Surcharge { get; set; }
    public decimal Discount { get; set; }
    public double DistanceKm { get; set; }
    public string? VoucherCode { get; set; }
    public DateTime PricedAt { get; set; }
    public DeliveryAddress? Address { get; set; }
    public Payment? Payment { get; set; }
    public Voucher? Voucher { get; set; }
    public string HubName { get; set; } = "";

    // Read-only data shown to the kitchen (NFR4: only the hub that cooks the order sees it)
    public string CustomerName { get; set; } = "";
    public string AddressText { get; set; } = "";
    public List<OrderLine> Lines { get; set; } = new();

    // ---------- UC1 ----------
    public void AddLine(MenuItem item, int qty)
    {
        if (qty <= 0) throw new ArgumentException("Quantity must be above 0.");
        var line = Lines.FirstOrDefault(l => l.ItemId == item.ItemId);
        if (line != null) { line.Quantity += qty; return; }
        Lines.Add(new OrderLine { ItemId = item.ItemId, ItemName = item.NameEn, Quantity = qty, UnitPrice = item.Price });
    }

    public void ApplyVoucher(Voucher? v)
    {
        Voucher = v;
        VoucherCode = v?.Code;
    }

    public void CalculateTotal(PricingPolicy policy, DateTime at)
    {
        PricedAt = at;
        ItemsSubtotal = Lines.Sum(l => l.LineTotal());
        DeliveryFee = policy.DeliveryFee(DistanceKm);
        Surcharge = policy.Surcharge(at);
        Discount = Voucher?.DiscountFor(ItemsSubtotal) ?? 0;
        Total = ItemsSubtotal + DeliveryFee + Surcharge - Discount;
    }

    // Post-condition 1 of UC1
    public void Place(DateTime now)
    {
        if (Lines.Count == 0) throw new InvalidOperationException("An order needs at least one line.");
        Status = OrderStatus.Placed;
        PlacedAt = now;
    }

    // ---------- UC2 ----------
    // Post-condition 1 of UC2
    public void Confirm(DateTime now)
    {
        if (Status != OrderStatus.Placed)
            throw new InvalidOperationException("Only a Placed order can be confirmed.");
        Status = OrderStatus.Confirmed;
        ConfirmedAt = now;
    }

    // Post-condition 2 of UC2
    public void Reject(OFDH.Domain.RejectReason reason, string? note)
    {
        if (Status != OrderStatus.Placed)
            throw new InvalidOperationException("Only a Placed order can be rejected.");
        Status = OrderStatus.Rejected;
        RejectReason = reason;
        RejectNote = note;
    }
}
