
namespace AzureKeyVaultEmulator.Keys.Factories;

public static class RsaKeyFactory
{
    private const int DefaultKeySize = 2048;

    public static System.Security.Cryptography.RSA CreateRsaKey(int? keySize)
    {
        return System.Security.Cryptography.RSA.Create(keySize ?? DefaultKeySize);
    }
        
}
