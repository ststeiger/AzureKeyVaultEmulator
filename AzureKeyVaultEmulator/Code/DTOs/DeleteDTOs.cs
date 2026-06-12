
namespace AzureKeyVaultEmulator;

public record ErrorResponse(
    [property:System.Text.Json.Serialization.JsonPropertyName("error")]
    string Error,
    [property:System.Text.Json.Serialization.JsonPropertyName("message")]
    string Message,
    [property:System.Text.Json.Serialization.JsonPropertyName("errorDetails")]
    string? ErrorDetails
);
public class DeletedKeyResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("key")]
    public Keys.Models.JsonWebKeyModel? Key { get; init; }

    [System.Text.Json.Serialization.JsonPropertyName("attributes")]
    public Keys.Models.KeyAttributesModel? Attributes { get; init; }

    [System.Text.Json.Serialization.JsonPropertyName("tags")]
    public object? Tags { get; init; }

    [System.Text.Json.Serialization.JsonPropertyName("deletedDate")]
    public long DeletedDate { get; init; }

    [System.Text.Json.Serialization.JsonPropertyName("scheduledPurgeDate")]
    public long ScheduledPurgeDate { get; init; }
}

public class DeletedSecretResponse
{
    [System.Text.Json.Serialization.JsonPropertyName("id")]
    public string? Id { get; init; }

    [System.Text.Json.Serialization.JsonPropertyName("attributes")]
    public Secrets.Models.SecretAttributesModel? Attributes { get; init; }

    [System.Text.Json.Serialization.JsonPropertyName("tags")]
    public object? Tags { get; init; }

    [System.Text.Json.Serialization.JsonPropertyName("contentType")]
    public string? ContentType { get; init; }

    [System.Text.Json.Serialization.JsonPropertyName("deletedDate")]
    public long DeletedDate { get; init; }

    [System.Text.Json.Serialization.JsonPropertyName("scheduledPurgeDate")]
    public long ScheduledPurgeDate { get; init; }
}
