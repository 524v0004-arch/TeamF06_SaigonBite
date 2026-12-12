namespace OFDH.Domain;

public class DeliveryAddress
{
    public AddressType Type { get; set; } = AddressType.Home;
    public string Street { get; set; } = "";
    public string District { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}
