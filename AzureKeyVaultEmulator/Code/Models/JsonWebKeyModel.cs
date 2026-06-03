using System.Security.Cryptography;
using System.Text.Json.Serialization;
using AzureKeyVaultEmulator.Keys.Constants;
using Microsoft.IdentityModel.Tokens;

namespace AzureKeyVaultEmulator.Keys.Models;

public class JsonWebKeyModel
{
    // ── JWK fields serialised to clients ─────────────────────────────────────

    [JsonPropertyName("crv")]
    public string? KeyCurve { get; set; }

    /// <summary>Private exponent – never serialised to the client.</summary>
    [JsonPropertyName("d")]
    [JsonIgnore]
    public string? D { get; set; }

    [JsonPropertyName("dp")]  public string? Dp  { get; set; }
    [JsonPropertyName("dq")]  public string? Dq  { get; set; }
    [JsonPropertyName("e")]   public string? E   { get; set; }
    [JsonPropertyName("k")]   public string? K   { get; set; }
    [JsonPropertyName("key_hsm")] public string? KeyHsm { get; set; }

    [JsonPropertyName("key_ops")]
    public System.Collections.Generic.List<string>? KeyOperations { get; set; }

    [JsonPropertyName("kty")]
    public string? KeyType { get; set; }

    [JsonPropertyName("kid")]
    public string? KeyIdentifier { get; set; }

    [JsonIgnore] public string? KeyName    { get; set; }
    [JsonIgnore] public string? KeyVersion { get; set; }

    [JsonPropertyName("n")]  public string? N  { get; set; }
    [JsonPropertyName("p")]  public string? P  { get; set; }
    [JsonPropertyName("q")]  public string? Q  { get; set; }
    [JsonPropertyName("qi")] public string? Qi { get; set; }
    [JsonPropertyName("x")]  public string? x  { get; set; }
    [JsonPropertyName("y")]  public string? y  { get; set; }

    // ── Internal: live RSA instance used for crypto ops ───────────────────────
    [JsonIgnore] private RSA?          _rsaKey;
    [JsonIgnore] private RSAParameters _rsaParameters;

    public JsonWebKeyModel() { }

    /// <summary>Construct from a freshly-generated RSA key (Create path).</summary>
    public JsonWebKeyModel(RSA rsaKey)
    {
        _rsaKey        = rsaKey;
        _rsaParameters = rsaKey.ExportParameters(includePrivateParameters: true);

        KeyType = "RSA";
        N  = Base64UrlEncoder.Encode(_rsaParameters.Modulus!);
        E  = Base64UrlEncoder.Encode(_rsaParameters.Exponent!);
        D  = Base64UrlEncoder.Encode(_rsaParameters.D!);
        Dp = Base64UrlEncoder.Encode(_rsaParameters.DP!);
        Dq = Base64UrlEncoder.Encode(_rsaParameters.DQ!);
        P  = Base64UrlEncoder.Encode(_rsaParameters.P!);
        Q  = Base64UrlEncoder.Encode(_rsaParameters.Q!);
        Qi = Base64UrlEncoder.Encode(_rsaParameters.InverseQ!);
    }

    /// <summary>
    /// Reconstruct from base64url strings retrieved from the database
    /// (used by the Get / Decrypt paths).
    /// </summary>
    public void HydrateRsaFromDb()
    {
        if (string.IsNullOrEmpty(N) || string.IsNullOrEmpty(E))
            throw new System.InvalidOperationException("Cannot hydrate RSA key: N or E is missing.");

        _rsaParameters = new RSAParameters
        {
            Modulus  = Base64UrlEncoder.DecodeBytes(N),
            Exponent = Base64UrlEncoder.DecodeBytes(E),
            D        = D  is null ? null : Base64UrlEncoder.DecodeBytes(D),
            DP       = Dp is null ? null : Base64UrlEncoder.DecodeBytes(Dp),
            DQ       = Dq is null ? null : Base64UrlEncoder.DecodeBytes(Dq),
            P        = P  is null ? null : Base64UrlEncoder.DecodeBytes(P),
            Q        = Q  is null ? null : Base64UrlEncoder.DecodeBytes(Q),
            InverseQ = Qi is null ? null : Base64UrlEncoder.DecodeBytes(Qi),
        };

        _rsaKey = RSA.Create();
        _rsaKey.ImportParameters(_rsaParameters);
    }

    // ── Crypto operations ────────────────────────────────────────────────────

    public byte[] Encrypt(KeyOperationParameters data) => data.Algorithm switch
    {
        EncryptionAlgorithms.RSA1_5   => RsaEncrypt(data.Data, RSAEncryptionPadding.Pkcs1),
        EncryptionAlgorithms.RSA_OAEP => RsaEncrypt(data.Data, RSAEncryptionPadding.OaepSHA1),
        _ => throw new System.NotImplementedException($"Algorithm '{data.Algorithm}' does not support Encryption")
    };

    public string Decrypt(KeyOperationParameters data) => data.Algorithm switch
    {
        EncryptionAlgorithms.RSA1_5   => RsaDecrypt(data.Data, RSAEncryptionPadding.Pkcs1),
        EncryptionAlgorithms.RSA_OAEP => RsaDecrypt(data.Data, RSAEncryptionPadding.OaepSHA1),
        _ => throw new System.NotImplementedException($"Algorithm '{data.Algorithm}' does not support Decryption")
    };

    private byte[] RsaEncrypt(string plaintext, RSAEncryptionPadding padding)
    {
        EnsureRsa();
        using var rsa = new RSACryptoServiceProvider(_rsaKey!.KeySize);
        rsa.ImportParameters(_rsaParameters);
        return rsa.Encrypt(Base64UrlEncoder.DecodeBytes(plaintext), padding);
    }

    private string RsaDecrypt(string ciphertext, RSAEncryptionPadding padding)
    {
        EnsureRsa();
        using var rsa = new RSACryptoServiceProvider(_rsaKey!.KeySize);
        rsa.ImportParameters(_rsaParameters);
        return Base64UrlEncoder.Encode(rsa.Decrypt(Base64UrlEncoder.DecodeBytes(ciphertext), padding));
    }

    private void EnsureRsa()
    {
        if (_rsaKey is null) HydrateRsaFromDb();
    }
}
