
namespace AzureKeyVaultEmulator.Data;


using Dapper;


/// <summary>
/// Resolves the numeric <c>app_id</c> for a (tenant_slug, app_slug) pair and
/// caches the result for the lifetime of this scoped instance.
/// </summary>
public interface IAppContextResolver
{
    System.Threading.Tasks.Task<long> ResolveAppIdAsync(System.Threading.CancellationToken ct = default);
}

public sealed class AppContextResolver 
    : IAppContextResolver
{
    private readonly IDbConnectionFactory m_db;
    private readonly string m_tenantSlug;
    private readonly string m_appSlug;
    private long? m_cachedAppId;

    public AppContextResolver(
        IDbConnectionFactory db, 
        Microsoft.Extensions.Configuration.IConfiguration cfg
    )
    {
        this.m_db = db; 
        this.m_tenantSlug = cfg["Vault:TenantSlug"] ?? "local";
        this.m_appSlug = cfg["Vault:AppSlug"]    ?? "default";
    }

    public async System.Threading.Tasks.Task<long> ResolveAppIdAsync(
        System.Threading.CancellationToken ct = default
    )
    {
        if (this.m_cachedAppId.HasValue) 
            return this.m_cachedAppId.Value;

        using System.Data.Common.DbConnection conn = await this.m_db.OpenAsync(ct);
        long? appId = await conn.ExecuteScalarAsync<long?>(
            """
            SELECT * FROM applications.tvf_resolve_app_id(@__tenant_slug, @__app_slug); 
            """,
            new { __tenant_slug = this.m_tenantSlug, __app_slug = this.m_appSlug });

        if (appId is null)
            throw new System.InvalidOperationException(
                $"No application found for tenant='{this.m_tenantSlug}' app='{this.m_appSlug}'. " +
                "Run the schema SQL seed first.");

        this.m_cachedAppId = appId;
        return appId.Value;
    }


}
