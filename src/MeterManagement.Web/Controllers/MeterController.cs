using MeterManagement.Core.Entities;
using MeterManagement.Core.Enums;
using MeterManagement.Core.Interfaces;
using MeterManagement.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MeterManagement.Web.Controllers;

/// <summary>
/// Controller for meter management
/// </summary>
public class MeterController : Controller
{
    private readonly IMeterService _meterService;

    public MeterController(IMeterService meterService)
    {
        _meterService = meterService;
    }

    public async Task<IActionResult> Index(string? search, MeterStatus? status, int page = 1)
    {
        var meters = await _meterService.GetAllAsync(new MeterFilterOptions
        {
            SearchTerm = search,
            Status = status,
            Page = page,
            PageSize = 20
        });

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.Page = page;

        return View(meters);
    }

    public IActionResult Create()
    {
        return View(new MeterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MeterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var meter = new Meter
            {
                MeterNumber = model.MeterNumber!,
                SerialNumber = model.SerialNumber ?? "",
                CustomerName = model.CustomerName ?? "",
                CustomerPhone = model.CustomerPhone ?? "",
                Location = model.Location ?? "",
                CurrentTariffId = model.TariffId
            };

            await _meterService.RegisterMeterAsync(meter, model.DeviceRootKey);
            TempData["Success"] = $"Meter {meter.MeterNumber} registered successfully!";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(model);
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var meter = await _meterService.GetByIdAsync(id);
        if (meter == null)
        {
            return NotFound();
        }

        return View(meter);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var meter = await _meterService.GetByIdAsync(id);
        if (meter == null)
        {
            return NotFound();
        }

        var model = new MeterViewModel
        {
            Id = meter.Id,
            MeterNumber = meter.MeterNumber,
            SerialNumber = meter.SerialNumber,
            CustomerName = meter.CustomerName,
            CustomerPhone = meter.CustomerPhone,
            Location = meter.Location,
            TariffId = meter.CurrentTariffId,
            Status = meter.Status
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MeterViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var meter = await _meterService.GetByIdAsync(id);
        if (meter == null)
        {
            return NotFound();
        }

        meter.SerialNumber = model.SerialNumber ?? "";
        meter.CustomerName = model.CustomerName ?? "";
        meter.CustomerPhone = model.CustomerPhone ?? "";
        meter.Location = model.Location ?? "";
        meter.CurrentTariffId = model.TariffId;
        meter.Status = model.Status;

        await _meterService.UpdateAsync(meter);
        TempData["Success"] = "Meter updated successfully!";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        await _meterService.DeactivateAsync(id);
        TempData["Success"] = "Meter deactivated successfully!";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Manufacture()
    {
        return View(new MeterManufacturingViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manufacture(MeterManufacturingViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var result = await _meterService.ProvisionNewMeterAsync(new MeterProvisioningRequest
            {
                CustomerName = model.CustomerName ?? "",
                CustomerPhone = model.CustomerPhone ?? "",
                Location = model.Location ?? "",
                TariffId = model.TariffId
            });

            // Map to ViewModel for Receipt
            var receiptModel = new ProvisioningReceiptViewModel
            {
                MeterNumber = result.Meter.MeterNumber,
                SerialNumber = result.Meter.SerialNumber,
                DeviceRootKey = result.DeviceRootKey,
                CustomerName = result.Meter.CustomerName,
                ManufactureDate = result.Meter.InstalledDate,
                InitialToken = result.InitialToken
            };

            // Pass ViewModel to Receipt view via TempData
            TempData["ProvisioningResult"] = System.Text.Json.JsonSerializer.Serialize(receiptModel);
            
            return RedirectToAction(nameof(ProvisioningReceipt));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(model);
        }
    }

    public IActionResult ProvisioningReceipt()
    {
        if (TempData["ProvisioningResult"] is string json)
        {
            var viewModel = System.Text.Json.JsonSerializer.Deserialize<ProvisioningReceiptViewModel>(json);
            if (viewModel != null)
            {
                return View(viewModel);
            }
        }
        
        return RedirectToAction(nameof(Index));
    }
}
