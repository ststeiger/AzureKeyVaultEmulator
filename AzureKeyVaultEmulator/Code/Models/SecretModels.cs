
namespace AzureKeyVaultEmulator.Secrets.Models;

public class SetSecretModel
{
    [System.Text.Json.Serialization.JsonPropertyName("value")]
    [System.ComponentModel.DataAnnotations.Required]
    public string Value { get; set; } = default!;

    [System.Text.Json.Serialization.JsonPropertyName("contentType")]
    public string? ContentType { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("attributes")]
    public SecretAttributesModel? SecretAttributes { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("tags")]
    public object? Tags { get; set; }
}

public class SecretAttributesModel
{
    [System.Text.Json.Serialization.JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("exp")]
    public int Expiration { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("nbf")]
    public int NotBefore { get; set; }
}

public class SecretResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public System.Uri? Id { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("value")]
    public string? Value { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("contentType")]
    public string? ContentType { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("attributes")]
    public SecretAttributesModel? Attributes { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("tags")]
    public object? Tags { get; set; }
}
