
namespace AzureKeyVaultEmulator.Keys.Services;


using AzureKeyVaultEmulator.Data;
using AzureKeyVaultEmulator.Keys.Factories;
using AzureKeyVaultEmulator.Keys.Models;

using Dapper;


public interface IKeyVaultKeyService
{
    System.Threading.Tasks.Task<KeyResponse?> GetAsync(
        string name, 
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<KeyResponse?> GetAsync(
        string name, 
        string version, 
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<KeyResponse> CreateKeyAsync(
        string name, 
        CreateKeyModel key, 
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<KeyOperationResult> EncryptAsync(
        string name, 
        string version, 
        KeyOperationParameters p,
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<KeyOperationResult> DecryptAsync(
        string name, 
        string version, 
        KeyOperationParameters p, 
        System.Threading.CancellationToken ct = default
    );


    System.Threading.Tasks.Task<PagedResponse<KeyListItem>> ListAsync(
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<PagedResponse<KeyListItem>> ListVersionsAsync(
        string name, 
        System.Threading.CancellationToken ct = default
    );

    System.Threading.Tasks.Task<DeletedKeyResponse?> DeleteAsync(
        string name, 
        System.Threading.CancellationToken ct = default
    );

}

public sealed class KeyVaultKeyService 
    : IKeyVaultKeyService
{
    private readonly IDbConnectionFactory _db;
    private readonly IAppContextResolver  _app;
    private readonly Microsoft.AspNetCore.Http.IHttpContextAccessor _http;

    public KeyVaultKeyService(
        IDbConnectionFactory db,
        IAppContextResolver  app,
        Microsoft.AspNetCore.Http.IHttpContextAccessor http
    )
    {
        _db   = db;
        _app  = app;
        _http = http;
    }

    // ── GET (latest version) ─────────────────────────────────────────────────

    public async System.Threading.Tasks.Task<KeyResponse?> GetAsync(
        string name, 
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);

        VaultKeyRow? row = await conn.QuerySingleOrDefaultAsync<VaultKeyRow>(
            """
            SELECT * FROM vault_keys 
            WHERE key_app_id = @AppId 
            AND key_name = @Name 
            AND key_is_latest = true 
            AND key_deleted_at IS NULL 
            ;
            """,
            new { AppId = appId, Name = name }
        );

        return row is null ? null : MapToResponse(row);
    }

    // ── GET (specific version) ───────────────────────────────────────────────

    public async System.Threading.Tasks.Task<KeyResponse?> GetAsync(
        string name, 
        string version,
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);

        VaultKeyRow? row = await conn.QuerySingleOrDefaultAsync<VaultKeyRow>(
            """
            SELECT * FROM vault_keys 
            WHERE key_app_id = @AppId 
            AND key_name = @Name 
            AND key_version = @Version 
            AND key_deleted_at IS NULL 
            ;
            """,
            new { AppId = appId, Name = name, Version = version }
        );

        return row is null ? null : MapToResponse(row);
    }


    // KeyVaultSecretService implementation
    public async System.Threading.Tasks.Task<PagedResponse<KeyListItem>> 
        ListAsync(
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);

        System.Collections.Generic.IEnumerable<KeyListRow> rows = 
            await conn.QueryAsync<KeyListRow>(
            """
            SELECT key_id, key_name, key_version, key_identifier,
                   key_type, key_operations, key_attributes, key_tags, key_created_at
            FROM vault_keys 
            WHERE key_app_id = @AppId 
            AND key_is_latest = true 
            AND key_deleted_at IS NULL 
            ;
            """,
            new { AppId = appId }
        );
        System.Collections.Generic.List<KeyListItem> items = 
            new System.Collections.Generic.List<KeyListItem>();

        foreach (KeyListRow row in rows)
        {
            items.Add(MapToListItem(row));
        }

        return new PagedResponse<KeyListItem>
        {
            Value = items
        };
    }

    public async System.Threading.Tasks.Task<PagedResponse<KeyListItem>> 
        ListVersionsAsync(
        string name,
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);

        System.Collections.Generic.IEnumerable<KeyListRow> rows = await conn.QueryAsync<KeyListRow>(
        """
        SELECT key_id, key_name, key_version, key_identifier, 
               key_type, key_operations, key_attributes, key_tags, key_created_at 
        FROM vault_keys 
        WHERE key_app_id = @AppId 
        AND key_name = @Name 
        AND key_deleted_at IS NULL 
        ;
        """,
            new { AppId = appId, Name = name }
        );

        System.Collections.Generic.List<KeyListItem> items = 
            new System.Collections.Generic.List<KeyListItem>();

        foreach (KeyListRow row in rows)
        {
            items.Add(MapToListItem(row));
        }

        return new PagedResponse<KeyListItem>
        {
            Value = items
        };
    }

    private static KeyListItem MapToListItem(KeyListRow row) => new()
    {
        KeyIdentifier = row.key_identifier,
        Attributes = row.key_attributes is null ? null
                        : System.Text.Json.JsonSerializer.Deserialize<KeyAttributesModel>(row.key_attributes),
        Tags = row.key_tags is null ? null
                        : System.Text.Json.JsonSerializer.Deserialize<object>(row.key_tags),
    };


    // Delete

    // KeyVaultKeyService
    public async System.Threading.Tasks.Task<DeletedKeyResponse?> DeleteAsync(
        string name, 
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);

        // fetch first so we can return the deleted object
        KeyResponse? existing = await GetAsync(name, ct);
        if (existing is null) 
            return null;

        await conn.ExecuteAsync(
        """
        UPDATE vault_keys 
            SET key_deleted_at = CURRENT_TIMESTAMP 
        WHERE key_app_id = @AppId 
        AND key_name = @Name 
        AND key_deleted_at IS NULL 
        ;
        """,
            new { AppId = appId, Name = name });

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return new DeletedKeyResponse()
        {
            Key = existing.Key,
            Attributes = existing.Attributes,
            Tags = existing.Tags,
            DeletedDate = now,
            ScheduledPurgeDate = now + (90 * 24 * 60 * 60), // 90 days, like real AKV
        };
    }


    // ── CREATE ───────────────────────────────────────────────────────────────

    public async System.Threading.Tasks.Task<KeyResponse> CreateKeyAsync(
        string name, 
        CreateKeyModel model,
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await _app.ResolveAppIdAsync(ct);

        JsonWebKeyModel jwk = model.KeyType switch
        {
            "RSA" => new JsonWebKeyModel(RsaKeyFactory.CreateRsaKey(model.KeySize)),
            _     => throw new System.NotImplementedException($"KeyType '{model.KeyType}' is not supported")
        };

        string version    = System.Guid.NewGuid().ToString("N");
        string identifier = BuildUri("keys", name, version);

        jwk.KeyName       = name;
        jwk.KeyVersion    = version;
        jwk.KeyIdentifier = identifier;
        jwk.KeyOperations = model.KeyOperations;

        using System.Data.Common.DbConnection conn = await _db.OpenAsync(ct);
        using System.Data.Common.DbTransaction tx   = conn.BeginTransaction();

        // Demote any existing latest
        await conn.ExecuteAsync(
            """
            UPDATE vault_keys 
                SET key_is_latest = false 
            WHERE key_app_id = @AppId 
            AND key_name = @Name 
            AND key_is_latest = true 
            AND key_deleted_at IS NULL 
            """,
            new { AppId = appId, Name = name }, tx);

        await conn.ExecuteAsync(
            """
            INSERT INTO vault_keys
            (
                 key_app_id, key_name, key_version, key_type, key_identifier,
                 key_n, key_e, key_d, key_p, key_q, key_dp, key_dq, key_qi,
                 key_size, key_operations, key_attributes, key_tags, key_is_latest 
            )
            VALUES
            (
                 @AppId, @Name, @Version, @KeyType, @KeyIdentifier,
                 @N, @E, @D, @P, @Q, @Dp, @Dq, @Qi,
                 @KeySize, @KeyOperations::jsonb, @KeyAttributes::jsonb, @KeyTags::jsonb, true 
            ); 
            """,
            new
            {
                AppId         = appId,
                Name          = name,
                Version       = version,
                KeyType       = model.KeyType,
                KeyIdentifier = identifier,
                jwk.N, jwk.E, jwk.D, jwk.P, jwk.Q, jwk.Dp, jwk.Dq, jwk.Qi,
                KeySize       = model.KeySize,
                KeyOperations = System.Text.Json.JsonSerializer.Serialize(model.KeyOperations),
                KeyAttributes = System.Text.Json.JsonSerializer.Serialize(model.KeyAttributes),
                KeyTags       = System.Text.Json.JsonSerializer.Serialize(model.Tags),
            }, tx);

        tx.Commit();

        return new KeyResponse
        {
            Key        = jwk,
            Attributes = model.KeyAttributes,
            Tags       = model.Tags
        };
    }

    // ── ENCRYPT ──────────────────────────────────────────────────────────────

    public async System.Threading.Tasks.Task<KeyOperationResult> EncryptAsync(
        string name, 
        string version, 
        KeyOperationParameters p,
        System.Threading.CancellationToken ct = default
    )
    {
        KeyResponse key = await GetAsync(name, version, ct)
                  ?? throw new System.Collections.Generic.KeyNotFoundException($"Key '{name}/{version}' not found.");

        string encrypted = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(key.Key!.Encrypt(p));
        return new KeyOperationResult { KeyIdentifier = key.Key.KeyIdentifier, Data = encrypted };
    }

    // ── DECRYPT ──────────────────────────────────────────────────────────────

    public async System.Threading.Tasks.Task<KeyOperationResult> DecryptAsync(
        string name, 
        string version, 
        KeyOperationParameters p, 
        System.Threading.CancellationToken ct = default
    )
    {
        KeyResponse key = await GetAsync(name, version, ct)
                  ?? throw new System.Collections.Generic.KeyNotFoundException($"Key '{name}/{version}' not found.");

        string decrypted = key.Key!.Decrypt(p);
        return new KeyOperationResult { KeyIdentifier = key.Key.KeyIdentifier, Data = decrypted };
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private string BuildUri(string resource, string name, string version)
    {
        Microsoft.AspNetCore.Http.HttpRequest req  = _http.HttpContext!.Request;
        int? port = req.Host.Port;
        return new System.UriBuilder(req.Scheme, req.Host.Host, port ?? -1, $"{resource}/{name}/{version}")
               .Uri.ToString();
    }

    private static KeyResponse MapToResponse(VaultKeyRow row)
    {
        JsonWebKeyModel jwk = new JsonWebKeyModel()
        {
            KeyType       = row.key_type,
            KeyIdentifier = row.key_identifier,
            KeyName       = row.key_name,
            KeyVersion    = row.key_version,
            N             = row.key_n,
            E             = row.key_e,
            D             = row.key_d,
            P             = row.key_p,
            Q             = row.key_q,
            Dp            = row.key_dp,
            Dq            = row.key_dq,
            Qi            = row.key_qi,
            KeyOperations = row.key_operations is null
                            ? null
                            : System.Text.Json.JsonSerializer.Deserialize<
                                System.Collections.Generic.List<string>
                                >(row.key_operations),
        };

        // Eagerly hydrate so crypto calls work immediately
        if (jwk.KeyType == "RSA") jwk.HydrateRsaFromDb();

        KeyAttributesModel? attributes = row.key_attributes is null
                         ? null
                         : System.Text.Json.JsonSerializer.Deserialize<KeyAttributesModel>(row.key_attributes);

        object? tags = row.key_tags is null
                   ? null
                   : System.Text.Json.JsonSerializer.Deserialize<object>(row.key_tags);

        return new KeyResponse { Key = jwk, Attributes = attributes, Tags = tags };
    }

    // ── Dapper row type ──────────────────────────────────────────────────────
    // ReSharper disable InconsistentNaming
    private sealed record VaultKeyRow(
        long   key_id,
        long key_app_id,
        string key_name,
        string key_version,
        string key_type,
        string key_identifier,
        string? key_n,
        string? key_e,
        string? key_d,
        string? key_p,
        string? key_q,
        string? key_dp,
        string? key_dq,
        string? key_qi,
        string? key_crv,
        string? key_x,
        string? key_y,
        int?    key_size,
        string? key_operations,
        string? key_attributes,
        string? key_tags,
        bool key_is_latest,

        System.DateTime key_created_at,
        System.DateTime? key_updated_at,
        System.DateTime? key_deleted_at
    );

    // if i ever need it non-positionally encoded
    private sealed class VaultKeyRow1
    {
        public long key_id { get; init; }
        public long key_app_id { get; init; }
        public string key_name { get; init; } = default!;
        public string key_version { get; init; } = default!;
        public string key_type { get; init; } = default!;
        public string key_identifier { get; init; } = default!;
        public string? key_n { get; init; }
        public string? key_e { get; init; }
        public string? key_d { get; init; }
        public string? key_p { get; init; }
        public string? key_q { get; init; }
        public string? key_dp { get; init; }
        public string? key_dq { get; init; }
        public string? key_qi { get; init; }
        public string? key_crv { get; init; }
        public string? key_x { get; init; }
        public string? key_y { get; init; }
        public int? key_size { get; init; }
        public string? key_operations { get; init; }
        public string? key_attributes { get; init; }
        public string? key_tags { get; init; }
        public bool key_is_latest { get; init; }
        public System.DateTime key_created_at { get; init; }
        public System.DateTime? key_updated_at { get; init; }
        public System.DateTime? key_deleted_at { get; init; }
    }

    // in KeyVaultKeyService
    private sealed class KeyListRow
    {
        public long key_id { get; init; }
        public string key_name { get; init; } = default!;
        public string key_version { get; init; } = default!;
        public string key_identifier { get; init; } = default!;
        public string key_type { get; init; } = default!;
        public string? key_operations { get; init; }
        public string? key_attributes { get; init; }
        public string? key_tags { get; init; }
        public System.DateTime key_created_at { get; init; }

        // We aren't mapping 
        // public System.DateTime? key_deleted_at { get; init; }
    }


}
