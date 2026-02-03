using MeterManagement.Core.DTOs;
using MeterManagement.Core.Entities;
using MeterManagement.Core.Interfaces;
using MeterManagement.Crypto;
using MeterManagement.Data.Repositories;
using Microsoft.Extensions.Configuration;

namespace MeterManagement.Services;

/// <summary>
/// Service for managing cryptographic keys
/// </summary>
public class KeyManagementService : IKeyManagementService
{
    private readonly MeterKeyRepository _keyRepo;
    private readonly byte[] _masterKey;

    public KeyManagementService(
        MeterKeyRepository keyRepo,
        IConfiguration configuration)
    {
        _keyRepo = keyRepo;
        
        // Get master key from configuration
        var masterKeyBase64 = configuration["Security:MasterKey"];
        if (string.IsNullOrEmpty(masterKeyBase64))
        {
            // Generate and log warning - in production this should fail
            _masterKey = KeyDerivation.GenerateMasterKey();
            Console.WriteLine("WARNING: Using auto-generated master key. Configure Security:MasterKey for production.");
        }
        else
        {
            _masterKey = Convert.FromBase64String(masterKeyBase64);
        }
    }

    public async Task<MeterKeyPair> GenerateKeysForMeterAsync(int meterId, string meterNumber, string? simulatorMasterKey = null)
    {
        // Use simulator's master key if provided, otherwise use global master key
        byte[] keySource;
        string? storedSimulatorKey = null;

        if (!string.IsNullOrEmpty(simulatorMasterKey))
        {
            keySource = Convert.FromBase64String(simulatorMasterKey);
            storedSimulatorKey = simulatorMasterKey; // Store for later retrieval
        }
        else
        {
            keySource = _masterKey;
        }

        // Derive keys from master key
        var (aesKey, hmacKey) = KeyDerivation.DeriveKeysForMeter(keySource, meterNumber);
        var meterIdHash = KeyDerivation.ComputeMeterIdHash(meterNumber);

        // Encrypt keys for storage (always using global master key)
        var encryptedAes = KeyDerivation.EncryptForStorage(aesKey, _masterKey);
        var encryptedHmac = KeyDerivation.EncryptForStorage(hmacKey, _masterKey);

        // Store in database
        var meterKey = new MeterKey
        {
            MeterId = meterId,
            EncryptedAesKey = encryptedAes,
            EncryptedHmacKey = encryptedHmac,
            MeterIdHash = meterIdHash,
            KeyVersion = 1,
            IsActive = true,
            SimulatorMasterKey = storedSimulatorKey
        };

        await _keyRepo.CreateAsync(meterKey);

        return new MeterKeyPair
        {
            AesKey = aesKey,
            HmacKey = hmacKey,
            MeterIdHash = meterIdHash,
            KeyVersion = 1
        };
    }

    public async Task<MeterKeyPair?> GetMeterKeysAsync(int meterId)
    {
        var meterKey = await _keyRepo.GetByMeterIdAsync(meterId);
        if (meterKey == null)
            return null;

        byte[] aesKey;
        byte[] hmacKey;
        byte[] meterIdHash;

        // If simulator master key is stored, derive keys from it
        // This ensures tokens generated here will work on the simulator
        if (!string.IsNullOrEmpty(meterKey.SimulatorMasterKey) && meterKey.Meter != null)
        {
            var simulatorKey = Convert.FromBase64String(meterKey.SimulatorMasterKey);
            (aesKey, hmacKey) = KeyDerivation.DeriveKeysForMeter(simulatorKey, meterKey.Meter.MeterNumber);
            meterIdHash = KeyDerivation.ComputeMeterIdHash(meterKey.Meter.MeterNumber);
        }
        else
        {
            // Fallback: decrypt stored keys using global master key
            aesKey = KeyDerivation.DecryptFromStorage(meterKey.EncryptedAesKey, _masterKey);
            hmacKey = KeyDerivation.DecryptFromStorage(meterKey.EncryptedHmacKey, _masterKey);
            meterIdHash = meterKey.MeterIdHash;
        }

        return new MeterKeyPair
        {
            AesKey = aesKey,
            HmacKey = hmacKey,
            MeterIdHash = meterIdHash,
            KeyVersion = meterKey.KeyVersion
        };
    }

    public async Task<MeterKeyPair> RotateKeysAsync(int meterId)
    {
        // Deactivate old key
        await _keyRepo.DeactivateAsync(meterId);

        // Get meter number - we need it for key derivation
        // In a real implementation, we'd pass this or look it up
        var meterNumber = $"METER_{meterId}"; // Placeholder

        // Generate new keys with incremented version
        var existingKey = await _keyRepo.GetByMeterIdAsync(meterId);
        var newVersion = (existingKey?.KeyVersion ?? 0) + 1;

        // Generate fresh random keys for rotation (not derived)
        var aesKey = KeyDerivation.GenerateRandomKey(16);
        var hmacKey = KeyDerivation.GenerateRandomKey(32);
        var meterIdHash = KeyDerivation.ComputeMeterIdHash(meterNumber);

        // Encrypt and store
        var encryptedAes = KeyDerivation.EncryptForStorage(aesKey, _masterKey);
        var encryptedHmac = KeyDerivation.EncryptForStorage(hmacKey, _masterKey);

        var newKey = new MeterKey
        {
            MeterId = meterId,
            EncryptedAesKey = encryptedAes,
            EncryptedHmacKey = encryptedHmac,
            MeterIdHash = meterIdHash,
            KeyVersion = newVersion,
            IsActive = true
        };

        await _keyRepo.CreateAsync(newKey);

        return new MeterKeyPair
        {
            AesKey = aesKey,
            HmacKey = hmacKey,
            MeterIdHash = meterIdHash,
            KeyVersion = newVersion
        };
    }

    public byte[] ComputeMeterIdHash(string meterNumber)
    {
        return KeyDerivation.ComputeMeterIdHash(meterNumber);
    }
}
