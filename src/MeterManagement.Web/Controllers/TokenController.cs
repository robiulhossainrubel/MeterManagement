using MeterManagement.Core.DTOs;
using MeterManagement.Core.Enums;
using MeterManagement.Core.Interfaces;
using MeterManagement.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MeterManagement.Web.Controllers;

/// <summary>
/// Controller for token vending operations
/// </summary>
public class TokenController : Controller
{
    private readonly ITokenService _tokenService;
    private readonly IMeterService _meterService;

    public TokenController(ITokenService tokenService, IMeterService meterService)
    {
        _tokenService = tokenService;
        _meterService = meterService;
    }

    public IActionResult Index()
    {
        return View(new TokenVendingViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(TokenVendingViewModel model)
    {
        if (string.IsNullOrEmpty(model.MeterNumber))
        {
            ModelState.AddModelError("MeterNumber", "Meter number is required");
            return View("Index", model);
        }

        // Find meter
        var meter = await _meterService.GetByMeterNumberAsync(model.MeterNumber);
        if (meter == null)
        {
            ModelState.AddModelError("MeterNumber", "Meter not found");
            return View("Index", model);
        }

        if (model.Amount <= 0)
        {
            ModelState.AddModelError("Amount", "Amount must be greater than 0");
            return View("Index", model);
        }

        // Generate token
        var request = new TokenGenerationRequest
        {
            MeterId = meter.Id,
            TokenType = model.TokenType,
            Amount = model.Amount,
            GeneratedById = 1, // TODO: Get from session
            Reference = model.Reference,
            PaymentAmount = model.PaymentAmount
        };

        var result = await _tokenService.GenerateTokenAsync(request);

        if (result.IsSuccess)
        {
            model.GeneratedToken = result.FormattedToken;
            model.TokenId = result.TokenId;
            model.Success = true;
            model.Message = "Token generated successfully!";
        }
        else
        {
            model.Success = false;
            model.Message = result.ErrorMessage;
        }

        return View("Index", model);
    }

    public async Task<IActionResult> History(int meterId)
    {
        var meter = await _meterService.GetByIdAsync(meterId);
        if (meter == null)
        {
            return NotFound();
        }

        var tokens = await _tokenService.GetTokenHistoryAsync(meterId);

        ViewBag.Meter = meter;
        return View(tokens);
    }

    [HttpGet]
    public async Task<IActionResult> GetMeterInfo(string meterNumber)
    {
        var meter = await _meterService.GetByMeterNumberAsync(meterNumber);
        if (meter == null)
        {
            return Json(new { found = false });
        }

        return Json(new
        {
            found = true,
            id = meter.Id,
            meterNumber = meter.MeterNumber,
            customerName = meter.CustomerName,
            balance = meter.CurrentBalance,
            tariff = meter.CurrentTariff?.Name,
            rate = meter.CurrentTariff?.RatePerKwh
        });
    }
}
