using Dapper;
using System.Threading;
using System.Threading.Tasks;

namespace AzureKeyVaultEmulator.Data;

/// <summary>
/// Resolves the numeric <c>app_id</c> for a (tenant_slug, app_slug) pair and
/// caches the result for the lifetime of this scoped instance.
/// </summary>
public interface IAppContextResolver
{
    Task<long> ResolveAppIdAsync(CancellationToken ct = default);
}

public sealed class AppContextResolver 
    : IAppContextResolver
{
    private readonly IDbConnectionFactory _db;
    private readonly string _tenantSlug;
    private readonly string _appSlug;
    private long? _cachedAppId;

    public AppContextResolver(
        IDbConnectionFactory db, 
        Microsoft.Extensions.Configuration.IConfiguration cfg
    )
    {
        _db = db;
        _tenantSlug = cfg["Vault:TenantSlug"] ?? "local";
        _appSlug    = cfg["Vault:AppSlug"]    ?? "default";
    }

    public async Task<long> ResolveAppIdAsync(CancellationToken ct = default)
    {
        if (_cachedAppId.HasValue) return _cachedAppId.Value;

        using var conn = await _db.OpenAsync(ct);
        var appId = await conn.ExecuteScalarAsync<long?>(
            """
            SELECT a.app_id
            FROM   applications a
            JOIN   tenants      t ON t.tenant_id = a.tenant_id
            WHERE  t.tenant_slug = @TenantSlug
              AND  a.app_slug    = @AppSlug
            """,
            new { TenantSlug = _tenantSlug, AppSlug = _appSlug });

        if (appId is null)
            throw new System.InvalidOperationException(
                $"No application found for tenant='{_tenantSlug}' app='{_appSlug}'. " +
                "Run the schema SQL seed first.");

        _cachedAppId = appId;
        return appId.Value;
    }
}
