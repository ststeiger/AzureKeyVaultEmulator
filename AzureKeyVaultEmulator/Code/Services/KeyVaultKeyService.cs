
namespace AzureKeyVaultEmulator.Keys.Services;

using Dapper;


public interface IKeyVaultKeyService
{
    System.Threading.Tasks.Task<Models.KeyResponse?> GetAsync(
        string name,
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<Models.KeyResponse?> GetAsync(
        string name,
        string version,
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<Models.KeyResponse> CreateKeyAsync(
        string name,
        Models.CreateKeyModel key,
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<Models.KeyOperationResult> EncryptAsync(
        string name,
        string version,
        Models.KeyOperationParameters p,
        System.Threading.CancellationToken ct = default
    );
    System.Threading.Tasks.Task<Models.KeyOperationResult> DecryptAsync(
        string name,
        string version,
        Models.KeyOperationParameters p,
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
    private readonly Data.IDbConnectionFactory m_db;
    private readonly Data.IAppContextResolver m_app;
    private readonly Microsoft.AspNetCore.Http.IHttpContextAccessor m_http;

    public KeyVaultKeyService(
        Data.IDbConnectionFactory db,
        Data.IAppContextResolver app,
        Microsoft.AspNetCore.Http.IHttpContextAccessor http
    )
    {
        this.m_db = db;
        this.m_app = app;
        this.m_http = http;
    }

    // ── GET (latest version) ─────────────────────────────────────────────────

    public async System.Threading.Tasks.Task<Models.KeyResponse?> GetAsync(
        string name,
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await this.m_app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await this.m_db.OpenAsync(ct);

        VaultKeyRow? row = await conn.QuerySingleOrDefaultAsync<VaultKeyRow>(
            """
            SELECT * FROM keys.tvf_key_latest(@__app_id, @__name); 
            """,
            new { __app_id = appId, __name = name }
        );

        return row is null ? null : MapToResponse(row);
    }

    // ── GET (specific version) ───────────────────────────────────────────────

    public async System.Threading.Tasks.Task<Models.KeyResponse?> GetAsync(
        string name,
        string version,
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await this.m_app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await this.m_db.OpenAsync(ct);

        VaultKeyRow? row = await conn.QuerySingleOrDefaultAsync<VaultKeyRow>(
            """
            SELECT * FROM keys.tvf_key_version(@__app_id, @__name, @__version); 
            """,
            new { __app_id = appId, __name = name, __version = version }
        );

        return row is null ? null : MapToResponse(row);
    }


    public async System.Threading.Tasks.Task<PagedResponse<KeyListItem>>
        ListAsync(
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await this.m_app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await this.m_db.OpenAsync(ct);

        System.Collections.Generic.IEnumerable<KeyListRow> rows =
            await conn.QueryAsync<KeyListRow>(
            """
            SELECT * FROM keys.tvf_key_list(@__app_id); 
            """,
            new { __app_id = appId }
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
        long appId = await this.m_app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await this.m_db.OpenAsync(ct);

        System.Collections.Generic.IEnumerable<KeyListRow> rows = await conn.QueryAsync<KeyListRow>(
        """
        SELECT * FROM keys.tvf_key_versions(@__app_id, @__key_name); 
        """,
            new { __app_id = appId, __key_name = name }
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
                        : System.Text.Json.JsonSerializer.Deserialize<
                            Models.KeyAttributesModel>(row.key_attributes),
        Tags = row.key_tags is null ? null
                        : System.Text.Json.JsonSerializer.Deserialize<object>(row.key_tags),
    };


    public async System.Threading.Tasks.Task<DeletedKeyResponse?> DeleteAsync(
        string name,
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await this.m_app.ResolveAppIdAsync(ct);
        using System.Data.Common.DbConnection conn = await this.m_db.OpenAsync(ct);

        // fetch first so we can return the deleted object
        Models.KeyResponse? existing = await GetAsync(name, ct);
        if (existing is null)
            return null;

        await conn.ExecuteAsync(
          "keys.usp_key_delete",
          new
          {
              __app_id = appId,
              __key_name = name
          },
          commandType: System.Data.CommandType.StoredProcedure
        );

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

    public async System.Threading.Tasks.Task<Models.KeyResponse> CreateKeyAsync(
        string name,
        Models.CreateKeyModel model,
        System.Threading.CancellationToken ct = default
    )
    {
        long appId = await this.m_app.ResolveAppIdAsync(ct);

        Models.JsonWebKeyModel jwk;

        switch (model.KeyType)
        {
            case "RSA":
                jwk = new Models.JsonWebKeyModel(
                    Factories.RsaKeyFactory.CreateRsaKey(model.KeySize)
                );
                break;

            default:
                throw new System.NotImplementedException($"KeyType '{model.KeyType}' is not supported");
        } // End Switch 

        string version = System.Guid.NewGuid().ToString("N");
        string identifier = BuildUri("keys", name, version);

        jwk.KeyName = name;
        jwk.KeyVersion = version;
        jwk.KeyIdentifier = identifier;
        jwk.KeyOperations = model.KeyOperations;

        using System.Data.Common.DbConnection conn = await this.m_db.OpenAsync(ct);


        await conn.ExecuteAsync(
             "keys.usp_key_version_create",
             new
             {
                 __app_id = appId,
                 __name = name,
                 __version = version,
                 __key_type = model.KeyType,
                 __key_identifier = identifier,
                 __key_size = model.KeySize,

                 __n = jwk.N,
                 __e = jwk.E,
                 __d = jwk.D,
                 __p = jwk.P,
                 __q = jwk.Q,
                 __dp = jwk.Dp,
                 __dq = jwk.Dq,
                 __qi = jwk.Qi,

                 __key_operations = System.Text.Json.JsonSerializer.Serialize(model.KeyOperations),
                 __key_attributes = System.Text.Json.JsonSerializer.Serialize(model.KeyAttributes),
                 __key_tags = System.Text.Json.JsonSerializer.Serialize(model.Tags),
             },
             commandType: System.Data.CommandType.StoredProcedure
         );

        return new Models.KeyResponse()
        {
            Key = jwk,
            Attributes = model.KeyAttributes,
            Tags = model.Tags
        };
    }

    // ── ENCRYPT ──────────────────────────────────────────────────────────────

    public async System.Threading.Tasks.Task<Models.KeyOperationResult> EncryptAsync(
        string name,
        string version,
        Models.KeyOperationParameters p,
        System.Threading.CancellationToken ct = default
    )
    {
        Models.KeyResponse key = await GetAsync(name, version, ct)
                  ?? throw new System.Collections.Generic.KeyNotFoundException($"Key '{name}/{version}' not found.");

        string encrypted = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(key.Key!.Encrypt(p));
        
        return new Models.KeyOperationResult() { 
            KeyIdentifier = key.Key.KeyIdentifier, 
            Data = encrypted 
        };
    }

    // ── DECRYPT ──────────────────────────────────────────────────────────────

    public async System.Threading.Tasks.Task<Models.KeyOperationResult> DecryptAsync(
        string name,
        string version,
        Models.KeyOperationParameters p,
        System.Threading.CancellationToken ct = default
    )
    {
        Models.KeyResponse key = await GetAsync(name, version, ct)
                  ?? throw new System.Collections.Generic.KeyNotFoundException($"Key '{name}/{version}' not found.");

        string decrypted = key.Key!.Decrypt(p);
        return new Models.KeyOperationResult() { 
            KeyIdentifier = key.Key.KeyIdentifier, 
            Data = decrypted 
        };
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private string BuildUri(string resource, string name, string version)
    {
        Microsoft.AspNetCore.Http.HttpRequest req = this.m_http.HttpContext!.Request;
        int? port = req.Host.Port;
        return new System.UriBuilder(req.Scheme, req.Host.Host, port ?? -1, $"{resource}/{name}/{version}")
               .Uri.ToString();
    }

    private static Models.KeyResponse MapToResponse(VaultKeyRow row)
    {
        Models.JsonWebKeyModel jwk = new Models.JsonWebKeyModel()
        {
            KeyType = row.key_type,
            KeyIdentifier = row.key_identifier,
            KeyName = row.key_name,
            KeyVersion = row.key_version,
            N = row.key_n,
            E = row.key_e,
            D = row.key_d,
            P = row.key_p,
            Q = row.key_q,
            Dp = row.key_dp,
            Dq = row.key_dq,
            Qi = row.key_qi,
            KeyOperations = row.key_operations is null
                            ? null
                            : System.Text.Json.JsonSerializer.Deserialize<
                                System.Collections.Generic.List<string>
                                >(row.key_operations),
        };

        // Eagerly hydrate so crypto calls work immediately
        if (jwk.KeyType == "RSA")
            jwk.HydrateRsaFromDb();

        Models.KeyAttributesModel? attributes = row.key_attributes is null
                         ? null
                         : System.Text.Json.JsonSerializer.Deserialize<
                             Models.KeyAttributesModel>(row.key_attributes)
        ;

        object? tags = row.key_tags is null
                   ? null
                   : System.Text.Json.JsonSerializer.Deserialize<object>(row.key_tags)
        ;

        return new Models.KeyResponse()
        {
            Key = jwk,
            Attributes = attributes,
            Tags = tags
        };
    }

    // ── Dapper row type ──────────────────────────────────────────────────────
    // ReSharper disable InconsistentNaming
    private sealed record VaultKeyRow(
        long key_id,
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
        int? key_size,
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
