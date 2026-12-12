using OFDH.Domain;

namespace OFDH.Models;

public class QueueViewModel
{
    public Hub Hub { get; set; } = new();
    public List<Hub> AllHubs { get; set; } = new();
    public List<Order> Orders { get; set; } = new();
    public int Load { get; set; }
    public bool AtCapacity => Load >= Hub.Capacity;
}

public class OrderDetailsViewModel
{
    public Hub Hub { get; set; } = new();
    public Order Order { get; set; } = new();
    public int Load { get; set; }
    public bool AtCapacity => Load >= Hub.Capacity;
}
