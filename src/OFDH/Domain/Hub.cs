namespace OFDH.Domain;

// Hub: UC1 and UC2 view (final design class diagrams, Figures 21 and 24)
public class Hub
{
    public int HubId { get; set; }
    public string Name { get; set; } = "";
    public int Capacity { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int ActiveOrders { get; set; }   // filled by HubDA.FindInRange (view vw_HubLoad)

    // A-04: a hub has room while its active orders are below its capacity
    public bool HasCapacity(int activeOrders) => activeOrders < Capacity;
    public bool IsBusy(int activeOrders) => !HasCapacity(activeOrders);

    // A-07: straight-line distance (haversine) in km
    public double DistanceTo(DeliveryAddress a)
    {
        const double R = 6371.0;
        double dLat = (a.Latitude - Latitude) * Math.PI / 180.0;
        double dLon = (a.Longitude - Longitude) * Math.PI / 180.0;
        double x = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(Latitude * Math.PI / 180.0) * Math.Cos(a.Latitude * Math.PI / 180.0) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(x), Math.Sqrt(1 - x));
    }
}
