using MeterManagement.Core.Interfaces;
using MeterManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace MeterManagement.Web.Controllers;

/// <summary>
/// Dashboard controller - main admin panel view
/// </summary>
public class DashboardController : Controller
{
    private readonly IMeterService _meterService;
    private readonly AuditService _auditService;

    public DashboardController(IMeterService meterService, AuditService auditService)
    {
        _meterService = meterService;
        _auditService = auditService;
    }

    public async Task<IActionResult> Index()
    {
        var stats = await _meterService.GetStatisticsAsync();
        var recentLogs = await _auditService.GetRecentAsync(10);

        ViewBag.Statistics = stats;
        ViewBag.RecentLogs = recentLogs;

        return View();
    }
}
