using MeterManagement.Core.Enums;
using MeterManagement.Crypto;
using MeterManagement.Firmware;

namespace MeterManagement.Simulator;

/// <summary>
/// Console-based prepaid electricity meter simulator
/// Simulates real meter hardware behavior for testing token validation
/// </summary>
public class MeterSimulator
{
    private MeterState? _state;
    private TokenProcessor? _processor;
    private BalanceManager? _balanceManager;
    private bool _running = true;

    public async Task RunAsync()
    {
        Console.Clear();
        PrintHeader();

        // Load or create meter
        await LoadOrCreateMeterAsync();

        if (_state == null)
        {
            Console.WriteLine("Failed to initialize meter. Exiting.");
            return;
        }

        _processor = new TokenProcessor(_state);
        _balanceManager = new BalanceManager(_state);

        // Set up events
        _balanceManager.BalanceChanged += (s, e) =>
        {
            // Update display when balance changes during consumption
        };

        _balanceManager.LowBalanceWarning += (s, e) =>
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n⚠️  LOW BALANCE WARNING!");
            Console.ResetColor();
        };

        _balanceManager.BalanceExhausted += (s, e) =>
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n🔴 BALANCE EXHAUSTED - POWER DISCONNECTED");
            Console.ResetColor();
        };

        // Main loop
        while (_running)
        {
            PrintMeterDisplay();
            PrintMenu();
            
            var key = Console.ReadKey(true);
            await HandleInputAsync(key);
        }

        // Save state before exit
        await MeterStateStorage.SaveAsync(_state);
        Console.WriteLine("\nMeter state saved. Goodbye!");
    }

    private void PrintHeader()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(@"
╔═══════════════════════════════════════════════════════════════════╗
║                                                                   ║
║    ⚡ PREPAID ELECTRICITY METER SIMULATOR v1.0                    ║
║                                                                   ║
║    Custom Token-Based Metering System                             ║
║                                                                   ║
╚═══════════════════════════════════════════════════════════════════╝
");
        Console.ResetColor();
    }

    private async Task LoadOrCreateMeterAsync()
    {
        Console.WriteLine("Available options:");
        Console.WriteLine("  [1] Load existing meter");
        Console.WriteLine("  [2] Create new meter");
        Console.Write("\nSelect option: ");

        var option = Console.ReadLine()?.Trim();

        if (option == "1")
        {
            await LoadExistingMeterAsync();
        }
        else
        {
            await CreateNewMeterAsync();
        }
    }

    private async Task LoadExistingMeterAsync()
    {
        var savedMeters = MeterStateStorage.GetAllMeterNumbers().ToList();

        if (!savedMeters.Any())
        {
            Console.WriteLine("\nNo saved meters found. Creating new meter...\n");
            await CreateNewMeterAsync();
            return;
        }

        Console.WriteLine("\nSaved meters:");
        for (int i = 0; i < savedMeters.Count; i++)
        {
            Console.WriteLine($"  [{i + 1}] {savedMeters[i]}");
        }

        Console.Write("\nEnter meter number or selection: ");
        var input = Console.ReadLine()?.Trim();

        if (int.TryParse(input, out int selection) && selection > 0 && selection <= savedMeters.Count)
        {
            input = savedMeters[selection - 1];
        }

        _state = await MeterStateStorage.LoadByMeterNumberAsync(input ?? "");

        if (_state == null)
        {
            Console.WriteLine("Meter not found. Creating new meter...");
            await CreateNewMeterAsync();
        }
        else
        {
            Console.WriteLine($"\n✓ Loaded meter: {_state.MeterNumber}");
        }
    }

    private async Task CreateNewMeterAsync()
    {
        Console.Write("\nEnter meter number (or press Enter for auto): ");
        var meterNumber = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(meterNumber))
        {
            meterNumber = $"SIM{DateTime.Now:yyyyMMddHHmmss}";
        }

        Console.Write("Enter initial tariff rate (default 5.50): ");
        var rateInput = Console.ReadLine()?.Trim();
        var tariffRate = decimal.TryParse(rateInput, out var rate) ? rate : 5.50m;

        // Generate keys
        var masterKey = KeyDerivation.GenerateMasterKey();
        var (aesKey, hmacKey) = KeyDerivation.DeriveKeysForMeter(masterKey, meterNumber);
        var meterIdHash = KeyDerivation.ComputeMeterIdHash(meterNumber);

        _state = new MeterState
        {
            MeterNumber = meterNumber,
            SerialNumber = $"SN-{Guid.NewGuid().ToString()[..8].ToUpper()}",
            Balance = 0,
            TariffRate = tariffRate,
            LastTokenCounter = 0,
            AesKey = aesKey,
            HmacKey = hmacKey,
            MeterIdHash = meterIdHash,
            MasterKey = masterKey,
            Status = MeterStatus.Active,
            LowBalanceThreshold = 10m
        };

        await MeterStateStorage.SaveAsync(_state);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\n✓ Created new meter: {meterNumber}");
        Console.WriteLine($"  Keys generated and stored locally");
        Console.ResetColor();

        // Show the master key (for web system configuration)
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"\n⚠️  IMPORTANT: Save this master key for the web system:");
        Console.WriteLine($"  {Convert.ToBase64String(masterKey)}");
        Console.ResetColor();
        Console.WriteLine("\nPress any key to continue...");
        Console.ReadKey(true);
    }

    private void PrintMeterDisplay()
    {
        Console.Clear();
        
        var status = _state!.IsTampered ? "TAMPERED" : _state.Status.ToString().ToUpper();
        var statusColor = _state.IsTampered ? ConsoleColor.Red : ConsoleColor.Green;

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("┌─────────────────────────────────────────────────────────────┐");
        Console.WriteLine("│                    PREPAID ELECTRICITY METER                │");
        Console.WriteLine("├─────────────────────────────────────────────────────────────┤");
        Console.ResetColor();

        Console.Write("│  Meter No: ");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write($"{_state.MeterNumber,-20}");
        Console.ResetColor();
        Console.Write("  Serial: ");
        Console.Write($"{_state.SerialNumber,-15}");
        Console.WriteLine("│");

        Console.Write("│  Status:  ");
        Console.ForegroundColor = statusColor;
        Console.Write($"{status,-20}");
        Console.ResetColor();
        Console.Write("  Token#: ");
        Console.Write($"{_state.LastTokenCounter,-15}");
        Console.WriteLine("│");

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("├─────────────────────────────────────────────────────────────┤");
        Console.ResetColor();

        // Balance display
        Console.Write("│  ");
        Console.ForegroundColor = ConsoleColor.White;
        
        // Change background color based on status
        if (_state.EmergencyCreditDebt > 0)
        {
            Console.BackgroundColor = ConsoleColor.DarkRed;
        }
        else
        {
            Console.BackgroundColor = ConsoleColor.DarkBlue;
        }
        
        var balanceStr = $" BALANCE: {_state.Balance,10:F2} kWh ";
        Console.Write(balanceStr.PadRight(30));
        Console.ResetColor();
        
        Console.Write("  Tariff: ৳");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write($"{_state.TariffRate:F2}");
        Console.ResetColor();
        Console.WriteLine("/kWh   │");

        // Emergency Credit / Low Balance Warnings
        // Emergency Credit / Low Balance Warnings
        if (_state.EmergencyCreditDebt > 0)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write("│  ");
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write("⚠️  EMERGENCY DEBT ACTIVE  ");
            Console.ResetColor();
            
            var debtStr = $"Debt: {_state.EmergencyCreditDebt:F2} kWh";
            Console.Write($"{debtStr,25}");
            Console.WriteLine("│");
        }
        else if (_state.IsEmergencyCreditAvailable)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write("│  ");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("✓  EMERGENCY CREDIT AVAILABLE");
            Console.ResetColor();
            
            var limitStr = $"({_state.EmergencyCreditLimit} kWh)";
            Console.Write($"{limitStr,22}");
            Console.WriteLine("│");
        }
        else if (_state.IsLowBalance)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write("│  ");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("⚠️  LOW BALANCE - PLEASE RECHARGE");
            Console.ResetColor();
            Console.WriteLine("                        │");
        }
        else if (_state.IsLowBalance)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write("│  ");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("⚠️  LOW BALANCE - PLEASE RECHARGE");
            Console.ResetColor();
            Console.WriteLine("                        │");
        }

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("├─────────────────────────────────────────────────────────────┤");
        Console.ResetColor();

        // Stats
        Console.Write("│  Total Consumed: ");
        Console.Write($"{_state.TotalConsumed,10:F2} kWh");
        Console.Write("    Last Token: ");
        Console.Write($"{_state.LastTokenTime?.ToString("MM/dd HH:mm") ?? "Never",-10}");
        Console.WriteLine("   │");

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("└─────────────────────────────────────────────────────────────┘");
        Console.ResetColor();
    }

    private void PrintMenu()
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.Write("  [T] Enter Token    [S] Start/Stop Consumption    [Q] Quit");
        
        if (_state!.IsEmergencyCreditAvailable)
        {
             Console.ForegroundColor = ConsoleColor.Green;
             Console.Write("    [E] Activate Emergency Credit");
        }
        
        Console.ResetColor();
        Console.Write("\n  > ");
    }

    private async Task HandleInputAsync(ConsoleKeyInfo key)
    {
        switch (char.ToUpper(key.KeyChar))
        {
            case 'T':
                await EnterTokenAsync();
                break;
            case 'S':
                ToggleConsumption();
                break;
            case 'E': // Emergency Credit Activation
                if (_balanceManager!.ActivateEmergencyCredit())
                {
                    await MeterStateStorage.SaveAsync(_state);
                }
                break;
            case 'Q':
                _running = false;
                break;
        }
    }

    private async Task EnterTokenAsync()
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n╔═══════════════════════════════════════════╗");
        Console.WriteLine("║           ENTER RECHARGE TOKEN            ║");
        Console.WriteLine("╚═══════════════════════════════════════════╝\n");
        Console.ResetColor();

        Console.WriteLine("  Enter your 20-digit token (spaces OK):");
        Console.Write("  > ");

        var token = Console.ReadLine()?.Trim() ?? "";

        if (string.IsNullOrEmpty(token))
        {
            Console.WriteLine("\n  No token entered.");
            await Task.Delay(1500);
            return;
        }

        // Process token
        Console.WriteLine("\n  Processing token...");
        await Task.Delay(500); // Simulate processing time

        var result = _processor!.ProcessToken(token);

        if (result.IsSuccess)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n  ╔═══════════════════════════════════════════╗");
            Console.WriteLine("  ║           ✓ TOKEN ACCEPTED                ║");
            Console.WriteLine("  ╚═══════════════════════════════════════════╝");
            Console.ResetColor();

            Console.WriteLine($"\n  Token Type: {result.TokenType}");
            Console.WriteLine($"  Amount:     {result.Amount:F2} " + 
                (result.TokenType == TokenType.Credit ? "kWh" : 
                 result.TokenType == TokenType.Tariff ? "/kWh" : ""));

            // Check if any debt was repaid (we need to check the balance manager event, 
            // but since we don't have direct access to the event args here easily, 
            // we can check if emergency credit used decreased or just show the current state)
            
            // Actually, we can check the repayment logic in the processor but the processor 
            // calls the balance manager internally. 
            // A better way is to check the state directly if we want to show it.
            // But since we just processed it, the state is updated. 
            
            // Let's improve this by calculating difference or just showing status
            
            Console.WriteLine($"  New Balance: {_state!.Balance:F2} kWh");
            
            if (_state.EmergencyCreditEnabled && _state.EmergencyCreditDebt == 0)
            {
               // Just to ensure UI consistency if needed
            }

            // Save state after successful token
            await MeterStateStorage.SaveAsync(_state);
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n  ╔═══════════════════════════════════════════╗");
            Console.WriteLine("  ║           ✗ TOKEN REJECTED                ║");
            Console.WriteLine("  ╚═══════════════════════════════════════════╝");
            Console.ResetColor();

            Console.WriteLine($"\n  Error: {result.Result}");
            Console.WriteLine($"  {result.ErrorMessage}");
        }

        Console.WriteLine("\n  Press any key to continue...");
        Console.ReadKey(true);
    }

    private void ToggleConsumption()
    {
        if (_balanceManager!.IsConsuming)
        {
            _balanceManager.StopConsumption();
            Console.WriteLine("\n  ⏹️  Load disconnected - consumption stopped");
        }
        else
        {
            Console.Write("\n  Enter consumption rate (kWh/hour, default 1.0): ");
            var input = Console.ReadLine();
            var rate = decimal.TryParse(input, out var r) ? r : 1.0m;
            
            _balanceManager.StartConsumption(rate);
            Console.WriteLine($"\n  ▶️  Load connected - consuming {rate:F1} kWh/hour");
        }

        Thread.Sleep(1500);
    }
}
