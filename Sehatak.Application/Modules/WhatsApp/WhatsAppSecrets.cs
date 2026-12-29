using System.Security.Cryptography;
using System.Text;

namespace Sehatak.Application.Modules.WhatsApp;

/// <summary>Keeps the clinics' keys unreadable in the database and its backups.</summary>
public class WhatsAppSecrets(WhatsAppOptions options)
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    /// <param name="owner">The row that the text belongs to. A text copied to another row can't be read there.</param>
    public string Encrypt(string text, string owner)
    {
        var plain = Encoding.UTF8.GetBytes(text);
        var result = new byte[NonceSize + TagSize + plain.Length];
        var nonce = result.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(Key("token"), TagSize);
        aes.Encrypt(nonce, plain, result.AsSpan(NonceSize + TagSize), result.AsSpan(NonceSize, TagSize), Encoding.UTF8.GetBytes(owner));
        return Convert.ToBase64String(result);
    }

    /// <returns>Null when the text was encrypted with another key.</returns>
    public string? Decrypt(string encrypted, string owner)
    {
        try
        {
            var bytes = Convert.FromBase64String(encrypted);
            var plain = new byte[bytes.Length - NonceSize - TagSize];
            using var aes = new AesGcm(Key("token"), TagSize);
            aes.Decrypt(bytes.AsSpan(0, NonceSize), bytes.AsSpan(NonceSize + TagSize), bytes.AsSpan(NonceSize, TagSize), plain, Encoding.UTF8.GetBytes(owner));
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception e) when (e is CryptographicException or FormatException or OverflowException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// The two-step PIN of a number at Meta. It is worked out from the number's id, so a clinic that links the
    /// same number again gets the same PIN, which Meta asks for.
    /// </summary>
    public string PinOf(string phoneNumberId)
    {
        var hash = HMACSHA256.HashData(Key("pin"), Encoding.UTF8.GetBytes(phoneNumberId));
        return (BitConverter.ToUInt32(hash) % 1_000_000).ToString("D6");
    }

    private byte[] Key(string purpose) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(options.TokenKey!), 32, info: Encoding.UTF8.GetBytes($"whatsapp-{purpose}"));
}
