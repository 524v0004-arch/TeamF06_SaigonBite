namespace OFDH.Domain;

public class Hub
{
    public int HubId { get; set; }
    public string Name { get; set; } = "";
    public int Capacity { get; set; }

    // A-04: a hub has room while its active orders are below its capacity
    public bool HasCapacity(int activeOrders) => activeOrders < Capacity;
}
