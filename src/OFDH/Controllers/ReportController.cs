using Microsoft.AspNetCore.Mvc;
using OFDH.DataAccess;
using OFDH.Domain;
using OFDH.Models;

namespace OFDH.Controllers;

// UC4 Produce management reports - author 524V0004 (final design class diagram, Figure 30)
// Only the Manager role may open reports (FR20). The signed-in role is simulated (A-17).
public class ReportController : Controller
{
    private readonly ReportDA _da;
    private readonly HubDA _hubs;
    private readonly SettingDA _settings;

    public ReportController(ReportDA da, HubDA hubs, SettingDA settings)
    {
        _da = da; _hubs = hubs; _settings = settings;
    }

    private bool IsManager() => (HttpContext.Session.GetString("Role") ?? "Manager") == "Manager";

    // openReports()
    public IActionResult Index()
    {
        if (!IsManager()) return View("Denied");
        return View(new ReportViewModel
        {
            Hubs = _hubs.FindAll(),
            From = DateTime.Today.AddDays(-30),
            To = DateTime.Today
        });
    }

    // requestReport(type, from, to, hubId)
    [HttpPost]
    public IActionResult Run(ReportType type, DateTime? fromDate, DateTime? toDate, int hubId)
    {
        if (!IsManager()) return View("Denied");
        var vm = new ReportViewModel { Hubs = _hubs.FindAll(), Type = type, From = fromDate, To = toDate, HubId = hubId };

        var criteria = new ReportCriteria { Type = type, FromDate = fromDate ?? default, ToDate = toDate ?? default, HubId = hubId };
        var error = criteria.Validate(_settings.GetInt("ReportMaxMonths", 12));
        if (error != null) { vm.Error = error; return View("Index", vm); }          // exception 4a

        Report report = type switch
        {
            ReportType.Sales => new SalesReport(criteria),
            ReportType.HubWorkload => new HubWorkloadReport(criteria),
            _ => new DeliveryPerformanceReport(criteria)
        };
        report.Generate(_da);
        vm.Report = report;
        vm.NoData = report.IsEmpty();                                                // exception 5a
        return View("Index", vm);
    }
}
