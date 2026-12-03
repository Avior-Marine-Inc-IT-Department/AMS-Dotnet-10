using AviorCrewMgt.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace AviorCrewMgt.Web.Identity;

public sealed record VerifiedAccount(string Id, string UserName);

public sealed class LegacySignInService
{
    private readonly LegacyAccountReader _reader;
    private readonly PasswordHasher<string> _hasher = new();

    internal LegacySignInService(LegacyAccountReader reader)
    {
        _reader = reader;
    }

    public async Task<VerifiedAccount?> VerifyAsync(
        string userName,
        string password,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrEmpty(password))
        {
            return null;
        }

        var account = await _reader.FindByUserNameAsync(userName, cancellationToken);

        if (account is null || string.IsNullOrWhiteSpace(account.PasswordHash))
        {
            return null;
        }

        PasswordVerificationResult result;
        try
        {
            result = _hasher.VerifyHashedPassword(
                account.Id, account.PasswordHash, password);
        }
        catch (FormatException)
        {
            // A malformed stored hash cannot authenticate an account.
            return null;
        }

        return result switch
        {
            PasswordVerificationResult.Success
                or PasswordVerificationResult.SuccessRehashNeeded
                => new VerifiedAccount(account.Id, account.UserName),
            _ => null
        };
    }
}