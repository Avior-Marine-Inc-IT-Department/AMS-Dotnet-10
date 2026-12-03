using Microsoft.AspNetCore.Identity;
using Xunit;

namespace AviorCrewMgt.Tests;

public class LegacyPasswordCompatibilityTests
{
    // Synthetic legacy-format hash for the password "AMS-test-only".
    private const string LegacyHash =
        "AAARIjNEVWZ3iJmqu8zd7v+aPPtYGA5cRskpyUBQKmDlBKuyVzHeWG5XP3FClAAAxw==";

    [Theory]
    [InlineData("AMS-test-only", PasswordVerificationResult.SuccessRehashNeeded)]
    [InlineData("incorrect-password", PasswordVerificationResult.Failed)]
    public void Verifies_legacy_password(string password, PasswordVerificationResult expected)
    {
        var verifier = new PasswordHasher<string>();

        var result = verifier.VerifyHashedPassword("test-user", LegacyHash, password);

        Assert.Equal(expected, result);
    }
}