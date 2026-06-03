

namespace AzureKeyVaultEmulator
{
    // Generic paged response envelope - matches Azure SDK expectations
    public class PagedResponse<T>
    {
        [System.Text.Json.Serialization.JsonPropertyName("value")]
        public System.Collections.Generic.List<T> Value { get; init; } = [];

        [System.Text.Json.Serialization.JsonPropertyName("nextLink")]
        public string? NextLink { get; init; }
    }




    // Secret list item - NO value field, just metadata
    public class SecretListItem
    {
        [System.Text.Json.Serialization.JsonPropertyName("id")]
        public string? Id { get; init; }

        [System.Text.Json.Serialization.JsonPropertyName("attributes")]
        public Secrets.Models.SecretAttributesModel? Attributes { get; init; }

        [System.Text.Json.Serialization.JsonPropertyName("tags")]
        public object? Tags { get; init; }

        [System.Text.Json.Serialization.JsonPropertyName("contentType")]
        public string? ContentType { get; init; }
    }


    // Key list item - NO key material (no n, e, d etc.)
    public class KeyListItem
    {
        [System.Text.Json.Serialization.JsonPropertyName("kid")]
        public string? KeyIdentifier { get; init; }

        [System.Text.Json.Serialization.JsonPropertyName("attributes")]
        public Keys.Models.KeyAttributesModel? Attributes { get; init; }

        [System.Text.Json.Serialization.JsonPropertyName("tags")]
        public object? Tags { get; init; }
    }

}
