using System.Security.Cryptography;
using System.Text;
using MaintenanceAutomation.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace MaintenanceAutomation.Infrastructure.Services;

public class AesEncryptionService : IEncryptionService
{
    private readonly byte[] _key;
    private readonly byte[] _iv;

    public AesEncryptionService(IConfiguration config)
    {
        var keyStr = config["Encryption:Key"] ?? throw new InvalidOperationException("Encryption:Key not configured.");
        var ivStr  = config["Encryption:IV"]  ?? throw new InvalidOperationException("Encryption:IV not configured.");

        _key = PadOrTrim(keyStr, 32); 
        _iv  = PadOrTrim(ivStr,  16); 
    }

    public string Encrypt(string plainText)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV  = _iv;

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
        return Convert.ToBase64String(cipherBytes);
    }

    public string Decrypt(string cipherText)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV  = _iv;

        using var decryptor = aes.CreateDecryptor();
        var cipherBytes = Convert.FromBase64String(cipherText);
        var plainBytes  = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
        return Encoding.UTF8.GetString(plainBytes);
    }

    private static byte[] PadOrTrim(string value, int length)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var result = new byte[length];
        Array.Copy(bytes, result, Math.Min(bytes.Length, length));
        return result;
    }
}
