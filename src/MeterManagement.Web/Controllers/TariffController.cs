using MeterManagement.Core.Entities;
using MeterManagement.Services;
using Microsoft.AspNetCore.Mvc;

namespace MeterManagement.Web.Controllers;

/// <summary>
/// Controller for tariff management
/// </summary>
public class TariffController : Controller
{
    private readonly TariffService _tariffService;

    public TariffController(TariffService tariffService)
    {
        _tariffService = tariffService;
    }

    public async Task<IActionResult> Index()
    {
        var tariffs = await _tariffService.GetAllAsync();
        return View(tariffs);
    }

    public IActionResult Create()
    {
        return View(new Tariff { EffectiveFrom = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Tariff tariff)
    {
        if (!ModelState.IsValid)
        {
            return View(tariff);
        }

        await _tariffService.CreateAsync(tariff, 1); // TODO: Get user from session
        TempData["Success"] = "Tariff created successfully!";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var tariff = await _tariffService.GetByIdAsync(id);
        if (tariff == null)
        {
            return NotFound();
        }
        return View(tariff);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Tariff tariff)
    {
        if (id != tariff.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(tariff);
        }

        await _tariffService.UpdateAsync(tariff, 1);
        TempData["Success"] = "Tariff updated successfully!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _tariffService.DeleteAsync(id, 1);
        if (!result)
        {
            TempData["Error"] = "Cannot delete tariff that is in use by meters";
        }
        else
        {
            TempData["Success"] = "Tariff deleted successfully!";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var tariffs = await _tariffService.GetAllAsync(true);
        return Json(tariffs.Select(t => new { t.Id, t.Name, t.RatePerKwh }));
    }
}
