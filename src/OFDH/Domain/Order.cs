namespace OFDH.Domain;

// UC2 view of the Order class (final design class diagram, Figure 24).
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

    // Read-only data shown to the kitchen (NFR4: only the hub that cooks the order sees it)
    public string CustomerName { get; set; } = "";
    public string AddressText { get; set; } = "";
    public List<OrderLine> Lines { get; set; } = new();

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
