
namespace AzureKeyVaultEmulator.Keys.Models;


public class JsonWebKeyModel
{
    // ── JWK fields serialised to clients ─────────────────────────────────────

    [System.Text.Json.Serialization.JsonPropertyName("crv")]
    public string? KeyCurve { get; set; }

    /// <summary>Private exponent – never serialised to the client.</summary>
    [System.Text.Json.Serialization.JsonPropertyName("d")]
    [System.Text.Json.Serialization.JsonIgnore]
    public string? D { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("dp")]  public string? Dp  { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("dq")]  public string? Dq  { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("e")]   public string? E   { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("k")]   public string? K   { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("key_hsm")] public string? KeyHsm { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("key_ops")]
    public System.Collections.Generic.List<string>? KeyOperations { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("kty")]
    public string? KeyType { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("kid")]
    public string? KeyIdentifier { get; set; }

    [System.Text.Json.Serialization.JsonIgnore] 
    public string? KeyName    { get; set; }

    [System.Text.Json.Serialization.JsonIgnore] 
    public string? KeyVersion { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("n")]  
    public string? N  { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("p")]  
    public string? P  { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("q")]  
    public string? Q  { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("qi")] 
    public string? Qi { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("x")]  
    public string? x  { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("y")]  
    public string? y  { get; set; }

    // ── Internal: live RSA instance used for crypto ops ───────────────────────
    [System.Text.Json.Serialization.JsonIgnore] 
    private System.Security.Cryptography.RSA? _rsaKey;

    [System.Text.Json.Serialization.JsonIgnore] 
    private System.Security.Cryptography.RSAParameters _rsaParameters;

    public JsonWebKeyModel() 
    { }

    /// <summary>Construct from a freshly-generated RSA key (Create path).</summary>
    public JsonWebKeyModel(System.Security.Cryptography.RSA rsaKey)
    {
        _rsaKey = rsaKey;
        _rsaParameters = rsaKey.ExportParameters(includePrivateParameters: true);

        KeyType = "RSA";
        N  = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(_rsaParameters.Modulus!);
        E  = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(_rsaParameters.Exponent!);
        D  = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(_rsaParameters.D!);
        Dp = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(_rsaParameters.DP!);
        Dq = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(_rsaParameters.DQ!);
        P  = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(_rsaParameters.P!);
        Q  = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(_rsaParameters.Q!);
        Qi = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(_rsaParameters.InverseQ!);
    }

    /// <summary>
    /// Reconstruct from base64url strings retrieved from the database
    /// (used by the Get / Decrypt paths).
    /// </summary>
    public void HydrateRsaFromDb()
    {
        if (string.IsNullOrEmpty(N) || string.IsNullOrEmpty(E))
            throw new System.InvalidOperationException("Cannot hydrate RSA key: N or E is missing.");

        _rsaParameters = new System.Security.Cryptography.RSAParameters()
        {
            Modulus  = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(N),
            Exponent = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(E),
            D        = D  is null ? null : Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(D),
            DP       = Dp is null ? null : Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(Dp),
            DQ       = Dq is null ? null : Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(Dq),
            P        = P  is null ? null : Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(P),
            Q        = Q  is null ? null : Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(Q),
            InverseQ = Qi is null ? null : Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(Qi),
        };

        _rsaKey = System.Security.Cryptography.RSA.Create();
        _rsaKey.ImportParameters(_rsaParameters);
    }

    // ── Crypto operations ────────────────────────────────────────────────────

    public byte[] Encrypt(KeyOperationParameters data)
    {
        switch (data.Algorithm)
        {
            case Constants.EncryptionAlgorithms.RSA1_5:
                return RsaEncrypt(
                    data.Data, 
                    System.Security.Cryptography.RSAEncryptionPadding.Pkcs1
                );

            case Constants.EncryptionAlgorithms.RSA_OAEP:
                return RsaEncrypt(
                    data.Data, 
                    System.Security.Cryptography.RSAEncryptionPadding.OaepSHA1
                );

            default:
                throw new System.NotImplementedException($"Algorithm '{data.Algorithm}' does not support Encryption");
        }
    }

    public string Decrypt(KeyOperationParameters data)
    {
        switch (data.Algorithm)
        {
            case Constants.EncryptionAlgorithms.RSA1_5:
                return RsaDecrypt(
                    data.Data, 
                    System.Security.Cryptography.RSAEncryptionPadding.Pkcs1
                );

            case Constants.EncryptionAlgorithms.RSA_OAEP:
                return RsaDecrypt(
                    data.Data, 
                    System.Security.Cryptography.RSAEncryptionPadding.OaepSHA1
                );

            default:
                throw new System.NotImplementedException($"Algorithm '{data.Algorithm}' does not support Decryption");
        }
    }


    private byte[] RsaEncrypt(
        string plaintext, 
        System.Security.Cryptography.RSAEncryptionPadding padding
    )
    {
        EnsureRsa();
        using System.Security.Cryptography.RSACryptoServiceProvider rsa = 
            new System.Security.Cryptography.RSACryptoServiceProvider(_rsaKey!.KeySize)
        ;

        rsa.ImportParameters(_rsaParameters);
        return rsa.Encrypt(
            Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(plaintext), 
            padding
        );
    }

    private string RsaDecrypt(
        string ciphertext, 
        System.Security.Cryptography.RSAEncryptionPadding padding
    )
    {
        EnsureRsa();
        using System.Security.Cryptography.RSACryptoServiceProvider rsa = 
            new System.Security.Cryptography.RSACryptoServiceProvider(_rsaKey!.KeySize)
        ;

        rsa.ImportParameters(_rsaParameters);
        return Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(
            rsa.Decrypt(
                Microsoft.IdentityModel.Tokens.Base64UrlEncoder.DecodeBytes(ciphertext), 
                padding
            )
        );
    }

    private void EnsureRsa()
    {
        if (_rsaKey is null) 
            HydrateRsaFromDb();
    }

}
