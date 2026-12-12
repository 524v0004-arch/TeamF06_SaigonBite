namespace OFDH.Domain;

public class OrderLine
{
    public string ItemName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal() => Quantity * UnitPrice;
}
