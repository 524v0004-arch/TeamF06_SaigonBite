using OFDH.DataAccess;

namespace OFDH.Domain;

// UC4 Produce management reports - author 524V0004 (final design class diagram, Figure 30)
public class ReportCriteria
{
    public ReportType Type { get; set; }
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public int HubId { get; set; }   // 0 = all hubs

    // Exception 4a: start not after end, at most 12 months (setting ReportMaxMonths)
    public string? Validate(int maxMonths = 12)
    {
        if (FromDate == default || ToDate == default) return "Please choose a start date and an end date.";
        if (FromDate > ToDate) return "The start date must not be after the end date.";
        if (ToDate > FromDate.AddMonths(maxMonths)) return $"The period must be at most {maxMonths} months.";
        return null;
    }
}

public class ReportRow
{
    public string Label { get; set; } = "";
    public List<decimal> Values { get; set; } = new();
    public ReportRow() { }
    public ReportRow(string label, params decimal[] values) { Label = label; Values = values.ToList(); }
}

public abstract class Report
{
    protected ReportCriteria criteria;
    protected List<ReportRow> rows = new();

    protected Report(ReportCriteria c) { criteria = c; }

    public ReportCriteria Criteria => criteria;
    public List<ReportRow> Rows => rows;
    public abstract string Title { get; }
    public abstract string[] Columns { get; }          // first entry is the label column
    public abstract void Generate(ReportDA da);        // read-only (post-condition 4)
    public virtual ReportRow Totals()
    {
        var t = new ReportRow("Total");
        for (int i = 0; i < Columns.Length - 1; i++) t.Values.Add(rows.Sum(r => r.Values[i]));
        return t;
    }
    public bool IsEmpty() => rows.Count == 0;
}

// Sales: orders and revenue per day (A-12, A-22). BrandRows is a second table: revenue per brand.
public class SalesReport : Report
{
    public List<ReportRow> BrandRows { get; private set; } = new();
    public SalesReport(ReportCriteria c) : base(c) { }
    public override string Title => "Sales report";
    public override string[] Columns => new[] { "Day", "Orders", "Revenue (VND)" };
    public string[] BrandColumns => new[] { "Brand", "Orders", "Revenue (VND)" };
    public override void Generate(ReportDA da)
    {
        rows = da.SalesRows(criteria);
        BrandRows = da.SalesBrandRows(criteria);
    }
}

// Hub workload: orders per hour of the day and capacity use (A-12, A-22)
public class HubWorkloadReport : Report
{
    public HubWorkloadReport(ReportCriteria c) : base(c) { }
    public override string Title => "Hub workload report";
    public override string[] Columns => new[] { "Hour", "Orders", "Capacity use (%)" };
    public override void Generate(ReportDA da) { rows = da.WorkloadRows(criteria); }
    public override ReportRow Totals()
    {
        var t = new ReportRow("Total (peak use)");
        t.Values.Add(rows.Sum(r => r.Values[0]));
        t.Values.Add(rows.Count == 0 ? 0 : rows.Max(r => r.Values[1]));
        return t;
    }
}

// Delivery performance: delivered, failed, average minutes Placed to Delivered, failed rate (A-12)
public class DeliveryPerformanceReport : Report
{
    public DeliveryPerformanceReport(ReportCriteria c) : base(c) { }
    public override string Title => "Delivery performance report";
    public override string[] Columns => new[] { "Day", "Delivered", "Failed", "Average minutes", "Failed rate (%)" };
    public override void Generate(ReportDA da) { rows = da.DeliveryRows(criteria); }
    public override ReportRow Totals()
    {
        decimal delivered = rows.Sum(r => r.Values[0]);
        decimal failed = rows.Sum(r => r.Values[1]);
        decimal avg = delivered == 0 ? 0 : Math.Round(rows.Sum(r => r.Values[0] * r.Values[2]) / delivered, 1);
        decimal rate = delivered + failed == 0 ? 0 : Math.Round(failed * 100m / (delivered + failed), 1);
        return new ReportRow("Total", delivered, failed, avg, rate);
    }
}
