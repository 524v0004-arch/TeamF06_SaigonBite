using OFDH.Domain;

namespace OFDH.Models;

public class ReportViewModel
{
    public List<Hub> Hubs { get; set; } = new();
    public ReportType Type { get; set; } = ReportType.Sales;
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int HubId { get; set; }
    public string? Error { get; set; }
    public Report? Report { get; set; }
    public bool NoData { get; set; }
}
