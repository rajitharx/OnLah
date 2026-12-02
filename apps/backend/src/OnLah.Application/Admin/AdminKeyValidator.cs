using System.Security.Cryptography;
using System.Text;

namespace OnLah.Application.Admin;

public sealed class AdminKeyValidator(string? configuredKey)
{
    /// <summary>False when no admin key is set, in which case every admin request is refused.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(configuredKey);

    public bool IsValid(string? providedKey)
    {
        if (!IsConfigured || string.IsNullOrEmpty(providedKey))
            return false;

        // Hashing first gives both sides the same length, so the comparison time does not reveal the key's length.
        return CryptographicOperations.FixedTimeEquals(Digest(configuredKey!), Digest(providedKey));
    }

    private static byte[] Digest(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
