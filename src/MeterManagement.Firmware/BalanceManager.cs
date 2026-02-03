namespace MeterManagement.Firmware;

/// <summary>
/// Manages kWh balance and consumption simulation
/// </summary>
public class BalanceManager
{
    private readonly MeterState _state;
    private Timer? _consumptionTimer;
    private bool _isConsuming;

    /// <summary>
    /// Event fired when balance changes
    /// </summary>
    public event EventHandler<BalanceChangedEventArgs>? BalanceChanged;

    /// <summary>
    /// Event fired when balance reaches zero
    /// </summary>
    public event EventHandler? BalanceExhausted;

    /// <summary>
    /// Event fired when balance drops below threshold
    /// </summary>
    public event EventHandler? LowBalanceWarning;

    public BalanceManager(MeterState state)
    {
        _state = state;
    }

    /// <summary>
    /// Start simulating power consumption
    /// </summary>
    /// <param name="kWhPerHour">Simulated consumption rate</param>
    public void StartConsumption(decimal kWhPerHour = 1.0m)
    {
        if (_isConsuming) return;
        _isConsuming = true;

        // Calculate consumption per second
        var kWhPerSecond = kWhPerHour / 3600m;

        _consumptionTimer = new Timer(_ =>
        {
            if (_state.Balance <= 0)
            {
                StopConsumption();
                BalanceExhausted?.Invoke(this, EventArgs.Empty);
                return;
            }

            var consumed = Math.Min(kWhPerSecond, _state.Balance);
            var oldBalance = _state.Balance;
            _state.Balance -= consumed;
            _state.TotalConsumed += consumed;

            BalanceChanged?.Invoke(this, new BalanceChangedEventArgs
            {
                OldBalance = oldBalance,
                NewBalance = _state.Balance,
                Consumed = consumed
            });

            // Check low balance warning
            if (_state.IsLowBalance && oldBalance >= _state.LowBalanceThreshold)
            {
                LowBalanceWarning?.Invoke(this, EventArgs.Empty);
            }
        }, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    /// <summary>
    /// Stop simulating consumption
    /// </summary>
    public void StopConsumption()
    {
        _isConsuming = false;
        _consumptionTimer?.Dispose();
        _consumptionTimer = null;
    }

    /// <summary>
    /// Activate emergency credit if available
    /// </summary>
    /// <returns>True if activated, false otherwise</returns>
    public bool ActivateEmergencyCredit()
    {
        if (!_state.IsEmergencyCreditAvailable)
            return false;

        var amount = _state.EmergencyCreditLimit;
        var oldBalance = _state.Balance;
        
        // Add credit and create debt
        _state.Balance += amount;
        _state.EmergencyCreditDebt = amount;

        BalanceChanged?.Invoke(this, new BalanceChangedEventArgs
        {
            OldBalance = oldBalance,
            NewBalance = _state.Balance,
            Consumed = 0,
            Credited = amount
        });

        return true;
    }

    /// <summary>
    /// Add credit to balance (after repaying emergency credit if any)
    /// </summary>
    /// <returns>Amount used to repay emergency credit debt</returns>
    public decimal AddCredit(decimal kWh)
    {
        var oldBalance = _state.Balance;
        var emergencyRepaid = 0m;
        
        // If there is debt, repay it first
        if (_state.EmergencyCreditDebt > 0)
        {
            emergencyRepaid = Math.Min(kWh, _state.EmergencyCreditDebt);
            _state.EmergencyCreditDebt -= emergencyRepaid;
            kWh -= emergencyRepaid;
        }
        
        // Add remaining to balance
        _state.Balance += kWh;
        
        BalanceChanged?.Invoke(this, new BalanceChangedEventArgs
        {
            OldBalance = oldBalance,
            NewBalance = _state.Balance,
            Consumed = 0,
            Credited = kWh,
            EmergencyRepaid = emergencyRepaid
        });
        
        return emergencyRepaid;
    }

    /// <summary>
    /// Calculate estimated remaining time based on current consumption rate
    /// </summary>
    public TimeSpan EstimateRemainingTime(decimal kWhPerHour)
    {
        if (kWhPerHour <= 0 || _state.Balance <= 0)
            return TimeSpan.Zero;

        var hours = (double)(_state.Balance / kWhPerHour);
        return TimeSpan.FromHours(hours);
    }

    /// <summary>
    /// Get current consumption status
    /// </summary>
    public bool IsConsuming => _isConsuming;
}

/// <summary>
/// Event args for balance changes
/// </summary>
public class BalanceChangedEventArgs : EventArgs
{
    public decimal OldBalance { get; set; }
    public decimal NewBalance { get; set; }
    public decimal Consumed { get; set; }
    public decimal Credited { get; set; }
    public decimal EmergencyRepaid { get; set; }
}
