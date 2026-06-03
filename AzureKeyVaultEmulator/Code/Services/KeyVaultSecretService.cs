
namespace AzureKeyVaultEmulator.Secrets.Services;

using AzureKeyVaultEmulator.Data;
using AzureKeyVaultEmulator.Secrets.Models;

using Dapper;

public interface IKeyVaultSecretService
{
    System.Threading.Tasks.Task<SecretResponse?> GetAsync(
        string name,
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<SecretResponse?> GetAsync(
        string name, 
        string version, 
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<SecretResponse> SetSecretAsync(
        string name, SetSecretModel model,
        System.Threading.CancellationToken ct = default
    );

    System.Threading.Tasks.Task<PagedResponse<SecretListItem>> ListAsync(System.Threading.CancellationToken ct = default);
    System.Threading.Tasks.Task<PagedResponse<SecretListItem>> ListVersionsAsync(string name, System.Threading.CancellationToken ct = default);

    System.Threading.Tasks.Task<DeletedSecretResponse?> DeleteAsync(string name, System.Threading.CancellationToken ct = default);
}

public sealed class KeyVaultSecretService 
    : IKeyVaultSecretService
{
    private readonly IDbConnectionFactory _db;
    private readonly IAppContextResolver  _app;
    private readonly Microsoft.AspNetCore.Http.IHttpContextAccessor _http;

    public KeyVaultSecretService(
        IDbConnectionFactory db,
        IAppContextResolver  app,
        Microsoft.AspNetCore.Http.IHttpContextAccessor http
    )
    {
        _db   = db;
        _app  = app;
        _http = http;
    }

    // ── GET (latest) ─────────────────────────────────────────────────────────

    public async System.Threading.Tasks.Task<SecretResponse?> GetAsync(
        string name,
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);

        VaultSecretRow? row = await conn.QuerySingleOrDefaultAsync<VaultSecretRow>(
            """
            SELECT * FROM vault_secrets 
            WHERE secret_app_id = @AppId 
            AND secret_name = @Name 
            AND secret_is_latest = true 
            AND secret_deleted_at IS NULL 
            """,
            new { AppId = appId, Name = name }
        );

        return row is null ? null : MapToResponse(row);
    }

    // ── GET (specific version) ───────────────────────────────────────────────

    public async System.Threading.Tasks.Task<SecretResponse?> GetAsync(
        string name, 
        string version,
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);

        VaultSecretRow? row = await conn.QuerySingleOrDefaultAsync<VaultSecretRow>(
            """
            SELECT * FROM vault_secrets 
            WHERE secret_app_id = @AppId 
            AND secret_name = @Name 
            AND secret_version = @Version 
            AND secret_deleted_at IS NULL 
            """,
            new { AppId = appId, Name = name, Version = version });

        return row is null ? null : MapToResponse(row);
    }

    // ── SET (upsert latest) ──────────────────────────────────────────────────

    public async System.Threading.Tasks.Task<SecretResponse> SetSecretAsync(
        string name, 
        SetSecretModel model,
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);
        string version = System.Guid.NewGuid().ToString("N");
        string id = BuildUri("secrets", name, version);

        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);
        using System.Data.Common.DbTransaction tx = conn.BeginTransaction();

        // Demote existing latest
        await conn.ExecuteAsync(
            """
            UPDATE vault_secrets
                SET secret_is_latest = false 
            WHERE secret_app_id = @AppId
            AND secret_name = @Name 
            AND secret_is_latest = true 
            AND secret_deleted_at IS NULL 
            """,
            new { AppId = appId, Name = name }, tx);

        await conn.ExecuteAsync(
            """
            INSERT INTO vault_secrets
            (
                 secret_app_id, secret_name, secret_version, secret_identifier,
                 secret_value, secret_content_type, secret_attributes, secret_tags, secret_is_latest
            )
            VALUES
            (
                 @AppId, @Name, @Version, @SecretIdentifier,
                 @Value, @ContentType, @Attributes::jsonb, @Tags::jsonb, 
                 true
            )
            """,
            new
            {
                AppId            = appId,
                Name             = name,
                Version          = version,
                SecretIdentifier = id,
                Value            = model.Value,
                ContentType      = model.ContentType,
                Attributes       = System.Text.Json.JsonSerializer.Serialize(model.SecretAttributes),
                Tags             = System.Text.Json.JsonSerializer.Serialize(model.Tags),
            }, tx);

        tx.Commit();

        return new SecretResponse()
        {
            Id          = new System.Uri(id),
            Value       = model.Value,
            ContentType = model.ContentType,
            Attributes  = model.SecretAttributes,
            Tags        = model.Tags
        };
    }



    // KeyVaultSecretService implementation
    public async System.Threading.Tasks.Task<PagedResponse<SecretListItem>> 
        ListAsync(
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);

        System.Collections.Generic.IEnumerable<SecretListRow> rows = await conn.QueryAsync<SecretListRow>(
            """
            SELECT secret_id, secret_name, secret_version, secret_identifier,
                   secret_content_type, secret_attributes, secret_tags, secret_created_at
            FROM vault_secrets
            WHERE secret_app_id = @AppId
            AND secret_is_latest = true 
            AND secret_deleted_at IS NULL 
            """,
            new { AppId = appId }
        );

        System.Collections.Generic.List<SecretListItem> list = 
            new System.Collections.Generic.List<SecretListItem>();

        foreach (SecretListRow row in rows)
            list.Add(MapToListItem(row));

        return new PagedResponse<SecretListItem>()
        {
            Value = list
        };
    }

    public async System.Threading.Tasks.Task<PagedResponse<SecretListItem>> 
        ListVersionsAsync(
        string name, 
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);

        System.Collections.Generic.IEnumerable<SecretListRow> rows = 
            await conn.QueryAsync<SecretListRow>(
            """
        SELECT secret_id, secret_name, secret_version, secret_identifier, 
               content_type, secret_attributes, secret_tags, secret_created_at 
        FROM vault_secrets 
        WHERE secret_app_id = @AppId 
        AND secret_name = @Name 
        AND secret_deleted_at IS NULL 
        ORDER BY secret_created_at DESC 
        """,
            new { AppId = appId, Name = name }
        );


        System.Collections.Generic.List<SecretListItem> list = 
            new System.Collections.Generic.List<SecretListItem>();

        foreach (SecretListRow row in rows)
            list.Add(MapToListItem(row));

        return new PagedResponse<SecretListItem>()
        {
            Value = list
        };
    }

    private static SecretListItem MapToListItem(SecretListRow row) => new()
    {
        Id = row.secret_identifier,
        ContentType = row.secret_content_type,
        Attributes = row.secret_attributes is null ? null
                      : System.Text.Json.JsonSerializer.Deserialize<SecretAttributesModel>(row.secret_attributes),
        Tags = row.secret_tags is null ? null
                      : System.Text.Json.JsonSerializer.Deserialize<object>(row.secret_tags),
    };

    // DELETE 
    public async System.Threading.Tasks.Task<DeletedSecretResponse?> 
        DeleteAsync(
        string name, 
        System.Threading.CancellationToken ct = default
    )
    {
        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);

        SecretResponse? existing = await GetAsync(name, ct);
        if (existing is null) return null;

        long appId = await _app.ResolveAppIdAsync(ct);
        await conn.ExecuteAsync(
            """
            UPDATE vault_secrets 
                SET secret_deleted_at = CURRENT_TIMESTAMP 
            WHERE secret_app_id = @AppId 
            AND secret_name = @Name 
            AND secret_deleted_at IS NULL 
            """,
            new { AppId = appId, Name = name }
        );

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return new DeletedSecretResponse()
        {
            Id = existing.Id?.ToString(),
            Attributes = existing.Attributes,
            Tags = existing.Tags,
            ContentType = existing.ContentType,
            DeletedDate = now,
            ScheduledPurgeDate = now + (90 * 24 * 60 * 60),
        };
    }


    // ── Helpers ──────────────────────────────────────────────────────────────

    private string BuildUri(string resource, string name, string version)
    {
        Microsoft.AspNetCore.Http.HttpRequest req  = _http.HttpContext!.Request;
        int? port = req.Host.Port;
        return new System.UriBuilder(req.Scheme, req.Host.Host, port ?? -1, $"{resource}/{name}/{version}")
               .Uri.ToString();
    }

    private static SecretResponse MapToResponse(VaultSecretRow row)
    {
        SecretAttributesModel? attrs = row.secret_attributes is null
                    ? null
                    : System.Text.Json.JsonSerializer.Deserialize<SecretAttributesModel>(row.secret_attributes);

        object? tags = row.secret_tags is null
                   ? null
                   : System.Text.Json.JsonSerializer.Deserialize<object>(row.secret_tags);

        return new SecretResponse()
        {
            Id          = new System.Uri(row.secret_identifier),
            Value       = row.secret_value,
            ContentType = row.secret_content_type,
            Attributes  = attrs,
            Tags        = tags
        };
    }

    // ── Dapper row type ──────────────────────────────────────────────────────
    // ReSharper disable InconsistentNaming

    // Using classes is generally safer with Dapper —
    // With classes, it uses property setters so column order and missing columns don't matter,
    // whereas positional records require an exact match of name, type, and order.
    private sealed record VaultSecretRow(
        long    secret_id,
        long    secret_app_id,
        string  secret_name,
        string  secret_version,
        string  secret_identifier,
        string  secret_value,
        string? secret_content_type,
        string? secret_attributes,
        string? secret_tags,
        bool secret_is_latest,
        System.DateTime secret_created_at,
        System.DateTime? secret_deleted_at
    );

    // if i ever need non-positional, this is it: 
    private sealed class VaultSecretRow1
    {
        public long secret_id { get; init; }
        public long app_id { get; init; }
        public string secret_name { get; init; } = default!;
        public string secret_version { get; init; } = default!;
        public string secret_identifier { get; init; } = default!;
        public string secret_value { get; init; } = default!;
        public string? content_type { get; init; }
        public string? secret_attributes { get; init; }
        public string? secret_tags { get; init; }
        public bool secret_is_latest { get; init; }
        public System.DateTime secret_created_at { get; init; }
        public System.DateTime? secret_deleted_at { get; init; }
    }


    private sealed class SecretListRow
    {
        public long secret_id { get; init; }
        public string secret_name { get; init; } = default!;
        public string secret_version { get; init; } = default!;
        public string secret_identifier { get; init; } = default!;
        public string? secret_content_type { get; init; }
        public string? secret_attributes { get; init; }
        public string? secret_tags { get; init; }
        public System.DateTime secret_created_at { get; init; }
        public System.DateTime? secret_deleted_at { get; init; }
    }

}
