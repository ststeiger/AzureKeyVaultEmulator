
namespace AzureKeyVaultEmulator.Keys.Models;

public class CreateKeyModel
{
    [System.Text.Json.Serialization.JsonPropertyName("kty")]
    [System.ComponentModel.DataAnnotations.Required]
    public string KeyType { get; set; } = default!;

    [System.Text.Json.Serialization.JsonPropertyName("attributes")]
    public KeyAttributesModel? KeyAttributes { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("crv")]
    public string? KeyCurveName { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("key_ops")]
    public System.Collections.Generic.List<string>? KeyOperations { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("key_size")]
    public int? KeySize { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("tags")]
    public object? Tags { get; set; }
}

public class KeyAttributesModel
{
    [System.Text.Json.Serialization.JsonPropertyName("created")]
    public int Created { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("exp")]
    public int Expiration { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("nbf")]
    public int NotBefore { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("recoverableDays")]
    public int RecoverableDays { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("recoveryLevel")]
    public string? RecoveryLevel { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("updated")]
    public int Updated { get; set; }
}

public class KeyOperationParameters
{
    [System.Text.Json.Serialization.JsonPropertyName("alg")]
    public string Algorithm { get; set; } = default!;

    [System.Text.Json.Serialization.JsonPropertyName("value")]
    public string Data { get; set; } = default!;
}

public class KeyOperationResult
{
    [System.Text.Json.Serialization.JsonPropertyName("kid")]
    public string? KeyIdentifier { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("value")]
    public string? Data { get; set; }
}

public class KeyResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("key")]
    public JsonWebKeyModel? Key { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("attributes")]
    public KeyAttributesModel? Attributes { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("tags")]
    public object? Tags { get; set; }
}
