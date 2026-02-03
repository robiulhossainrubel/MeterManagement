using System.Text.Json;

namespace MeterManagement.Firmware;

/// <summary>
/// Manages persistent storage of meter state
/// In real hardware, this would be EEPROM or flash storage
/// </summary>
public static class MeterStateStorage
{
    /// <summary>
    /// Save meter state to file
    /// </summary>
    public static async Task SaveAsync(MeterState state, string? filePath = null)
    {
        filePath ??= state.StateFilePath ?? GetDefaultPath(state.MeterNumber);
        
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(new MeterStateData
        {
            MeterNumber = state.MeterNumber,
            SerialNumber = state.SerialNumber,
            Balance = state.Balance,
            TariffRate = state.TariffRate,
            LastTokenCounter = state.LastTokenCounter,
            IsTampered = state.IsTampered,
            Status = (int)state.Status,
            LowBalanceThreshold = state.LowBalanceThreshold,
            KeyVersion = state.KeyVersion,
            TotalConsumed = state.TotalConsumed,
            LastTokenTime = state.LastTokenTime,
            // Keys are stored base64 encoded
            AesKeyBase64 = Convert.ToBase64String(state.AesKey),
            HmacKeyBase64 = Convert.ToBase64String(state.HmacKey),
            MeterIdHashBase64 = Convert.ToBase64String(state.MeterIdHash),
            MasterKeyBase64 = state.MasterKey.Length > 0 ? Convert.ToBase64String(state.MasterKey) : null,
            // Emergency credit
            EmergencyCreditEnabled = state.EmergencyCreditEnabled,
            EmergencyCreditLimit = state.EmergencyCreditLimit,
            EmergencyCreditDebt = state.EmergencyCreditDebt
        }, new JsonSerializerOptions { WriteIndented = true });

        await File.WriteAllTextAsync(filePath, json);
    }

    /// <summary>
    /// Load meter state from file
    /// </summary>
    public static async Task<MeterState?> LoadAsync(string filePath)
    {
        if (!File.Exists(filePath))
            return null;

        var json = await File.ReadAllTextAsync(filePath);
        var data = JsonSerializer.Deserialize<MeterStateData>(json);
        
        if (data == null)
            return null;

        return new MeterState
        {
            MeterNumber = data.MeterNumber ?? string.Empty,
            SerialNumber = data.SerialNumber ?? string.Empty,
            Balance = data.Balance,
            TariffRate = data.TariffRate,
            LastTokenCounter = data.LastTokenCounter,
            IsTampered = data.IsTampered,
            Status = (Core.Enums.MeterStatus)data.Status,
            LowBalanceThreshold = data.LowBalanceThreshold,
            KeyVersion = data.KeyVersion,
            TotalConsumed = data.TotalConsumed,
            LastTokenTime = data.LastTokenTime,
            AesKey = string.IsNullOrEmpty(data.AesKeyBase64) 
                ? Array.Empty<byte>() 
                : Convert.FromBase64String(data.AesKeyBase64),
            HmacKey = string.IsNullOrEmpty(data.HmacKeyBase64) 
                ? Array.Empty<byte>() 
                : Convert.FromBase64String(data.HmacKeyBase64),
            MeterIdHash = string.IsNullOrEmpty(data.MeterIdHashBase64) 
                ? Array.Empty<byte>() 
                : Convert.FromBase64String(data.MeterIdHashBase64),
            MasterKey = string.IsNullOrEmpty(data.MasterKeyBase64)
                ? Array.Empty<byte>()
                : Convert.FromBase64String(data.MasterKeyBase64),
            StateFilePath = filePath,
            // Emergency credit
            EmergencyCreditEnabled = data.EmergencyCreditEnabled,
            EmergencyCreditLimit = data.EmergencyCreditLimit,
            EmergencyCreditDebt = data.EmergencyCreditDebt
        };
    }

    /// <summary>
    /// Load meter state by meter number
    /// </summary>
    public static async Task<MeterState?> LoadByMeterNumberAsync(string meterNumber)
    {
        var filePath = GetDefaultPath(meterNumber);
        return await LoadAsync(filePath);
    }

    /// <summary>
    /// Get default state file path for a meter
    /// </summary>
    public static string GetDefaultPath(string meterNumber)
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "MeterManagement", "Meters", $"{meterNumber}.json");
    }

    /// <summary>
    /// Check if state file exists for a meter
    /// </summary>
    public static bool Exists(string meterNumber)
    {
        return File.Exists(GetDefaultPath(meterNumber));
    }

    /// <summary>
    /// Delete meter state file
    /// </summary>
    public static void Delete(string meterNumber)
    {
        var path = GetDefaultPath(meterNumber);
        if (File.Exists(path))
            File.Delete(path);
    }

    /// <summary>
    /// Get all saved meter numbers
    /// </summary>
    public static IEnumerable<string> GetAllMeterNumbers()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var directory = Path.Combine(appData, "MeterManagement", "Meters");
        
        if (!Directory.Exists(directory))
            return Enumerable.Empty<string>();

        return Directory.GetFiles(directory, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(n => n != null)
            .Cast<string>();
    }
}

/// <summary>
/// Serializable meter state data
/// </summary>
internal class MeterStateData
{
    public string? MeterNumber { get; set; }
    public string? SerialNumber { get; set; }
    public decimal Balance { get; set; }
    public decimal TariffRate { get; set; }
    public int LastTokenCounter { get; set; }
    public bool IsTampered { get; set; }
    public int Status { get; set; }
    public decimal LowBalanceThreshold { get; set; }
    public int KeyVersion { get; set; }
    public decimal TotalConsumed { get; set; }
    public DateTime? LastTokenTime { get; set; }
    public string? AesKeyBase64 { get; set; }
    public string? HmacKeyBase64 { get; set; }
    public string? MeterIdHashBase64 { get; set; }
    public string? MasterKeyBase64 { get; set; }
    // Emergency credit
    public bool EmergencyCreditEnabled { get; set; } = true;
    public decimal EmergencyCreditLimit { get; set; } = 10m;
    public decimal EmergencyCreditDebt { get; set; }
}
