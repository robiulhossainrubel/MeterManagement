using MeterManagement.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace MeterManagement.Web.ViewModels;

public class MeterViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Meter number is required")]
    [StringLength(20, MinimumLength = 5, ErrorMessage = "Meter number must be 5-20 characters")]
    [Display(Name = "Meter Number")]
    public string? MeterNumber { get; set; }

    [Display(Name = "Serial Number")]
    public string? SerialNumber { get; set; }

    [Display(Name = "Customer Name")]
    public string? CustomerName { get; set; }

    [Phone(ErrorMessage = "Invalid phone number")]
    [Display(Name = "Customer Phone")]
    public string? CustomerPhone { get; set; }

    [Display(Name = "Location")]
    public string? Location { get; set; }

    [Display(Name = "Tariff")]
    public int TariffId { get; set; }

    public MeterStatus Status { get; set; }

    [Display(Name = "Device Root Key")]
    [StringLength(100, ErrorMessage = "Invalid key format")]
    public string? DeviceRootKey { get; set; }
}

public class TokenVendingViewModel
{
    [Required(ErrorMessage = "Meter number is required")]
    [Display(Name = "Meter Number")]
    public string? MeterNumber { get; set; }

    [Display(Name = "Token Type")]
    public TokenType TokenType { get; set; } = TokenType.Credit;

    [Required(ErrorMessage = "Amount is required")]
    [Range(0.1, 10000, ErrorMessage = "Amount must be between 0.1 and 10,000")]
    [Display(Name = "Amount (kWh)")]
    public decimal Amount { get; set; } = 10;

    [Display(Name = "Payment Amount")]
    public decimal? PaymentAmount { get; set; }

    [Display(Name = "Reference")]
    public string? Reference { get; set; }

    // Result fields
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? GeneratedToken { get; set; }
    public int? TokenId { get; set; }
}

public class DashboardViewModel
{
    public int TotalMeters { get; set; }
    public int ActiveMeters { get; set; }
    public int TodayTokens { get; set; }
    public decimal TodayRevenue { get; set; }
    public decimal TotalBalance { get; set; }
}

public class MeterManufacturingViewModel
{
    [Required(ErrorMessage = "Customer Name is required")]
    [Display(Name = "Customer Name")]
    public string? CustomerName { get; set; }

    [Phone(ErrorMessage = "Invalid phone number")]
    [Display(Name = "Customer Phone")]
    public string? CustomerPhone { get; set; }

    [Display(Name = "Location")]
    public string? Location { get; set; }

    [Display(Name = "Tariff Plan")]
    public int TariffId { get; set; }
}

public class ProvisioningReceiptViewModel
{
    public string MeterNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string DeviceRootKey { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime ManufactureDate { get; set; }
    public string InitialToken { get; set; } = string.Empty;
}
