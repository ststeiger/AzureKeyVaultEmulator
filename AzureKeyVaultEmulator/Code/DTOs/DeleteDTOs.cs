using AzureKeyVaultEmulator.Keys.Models;
using AzureKeyVaultEmulator.Secrets.Models;
using System.Text.Json.Serialization;

namespace AzureKeyVaultEmulator
{
    public class DeletedKeyResponse
    {
        [JsonPropertyName("key")]
        public JsonWebKeyModel? Key { get; init; }

        [JsonPropertyName("attributes")]
        public KeyAttributesModel? Attributes { get; init; }

        [JsonPropertyName("tags")]
        public object? Tags { get; init; }

        [JsonPropertyName("deletedDate")]
        public long DeletedDate { get; init; }

        [JsonPropertyName("scheduledPurgeDate")]
        public long ScheduledPurgeDate { get; init; }
    }

    public class DeletedSecretResponse
    {
        [JsonPropertyName("id")]
        public string? Id { get; init; }

        [JsonPropertyName("attributes")]
        public SecretAttributesModel? Attributes { get; init; }

        [JsonPropertyName("tags")]
        public object? Tags { get; init; }

        [JsonPropertyName("contentType")]
        public string? ContentType { get; init; }

        [JsonPropertyName("deletedDate")]
        public long DeletedDate { get; init; }

        [JsonPropertyName("scheduledPurgeDate")]
        public long ScheduledPurgeDate { get; init; }
    }
}
