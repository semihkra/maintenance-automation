using Microsoft.AspNetCore.Identity;
using MaintenanceAutomation.Application.Interfaces;

namespace MaintenanceAutomation.Infrastructure.Services;

public class PasswordHasherService : IPasswordHasher
{
    private static readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password)
        => _hasher.HashPassword(null!, password);

    public bool Verify(string password, string hash)
        => _hasher.VerifyHashedPassword(null!, hash, password) != PasswordVerificationResult.Failed;
}
