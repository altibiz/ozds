using System.Buffers.Text;
using System.Security.Cryptography;

namespace Ozds.Users.Authentication;

public static class TokenSecret
{
  private const char Separator = '.';
  private const int SecretLength = 32;

  public static (byte[] secret, string verifierHash) Generate()
  {
    var secret = RandomNumberGenerator.GetBytes(SecretLength);
    return (secret, Convert.ToHexString(SHA256.HashData(secret)));
  }

  public static string Format(string id, byte[] secret) =>
    $"{id}{Separator}{Base64Url.EncodeToString(secret)}";

  public static bool TryParse(string raw, out string id, out byte[] secret)
  {
    id = string.Empty;
    secret = [];

    var parts = raw.Split(Separator);
    if (parts.Length != 2 || !Guid.TryParse(parts[0], out var guid))
    {
      return false;
    }

    var buffer = new byte[SecretLength];
    if (
      !Base64Url.TryDecodeFromChars(parts[1], buffer, out var written)
      || written != SecretLength
    )
    {
      return false;
    }

    id = guid.ToString();
    secret = buffer;

    return true;
  }

  public static bool Verify(byte[] secret, string verifierHash) =>
    CryptographicOperations.FixedTimeEquals(
      SHA256.HashData(secret),
      Convert.FromHexString(verifierHash)
    );
}
