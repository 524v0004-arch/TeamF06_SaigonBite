using OFDH.Domain;

namespace OFDH.Models;

// UC1 view models - author 524V0004

// The draft order kept in the session between the screens (an MVC controller keeps no state itself).
public class OrderDraft
{
    public Order Order { get; set; } = new();
    public string CustomerName { get; set; } = "";
    public CustomerType CustomerType { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
}

public class AddressFormViewModel
{
    public List<Customer> Customers { get; set; } = new();
    public int CustomerId { get; set; }
    public string AddressType { get; set; } = "Home";
    public string Street { get; set; } = "12 Nguyen Hue";
    public string District { get; set; } = "District 1";
    public string Latitude { get; set; } = "10.7950";
    public string Longitude { get; set; } = "106.7000";
    public List<string> Errors { get; set; } = new();
}

public class HubOption
{
    public Hub Hub { get; set; } = new();
    public double DistanceKm { get; set; }
    public bool Quiet { get; set; }   // A-05: quiet hubs are shown first and marked faster
}

public class HubsViewModel
{
    public OrderDraft Draft { get; set; } = new();
    public List<HubOption> Options { get; set; } = new();
    public int BusyCount { get; set; }
}

public class MenuViewModel
{
    public OrderDraft Draft { get; set; } = new();
    public List<MenuItem> Items { get; set; } = new();
}

public class SummaryViewModel
{
    public OrderDraft Draft { get; set; } = new();
    public List<PaymentMethod> Methods { get; set; } = new();
}
