
namespace AzureKeyVaultEmulator.Data;

/// <summary>
/// Opens a fresh SQL connection on every call.
/// Register as Scoped or Transient; the caller is responsible for disposal.
/// </summary>
public interface IDbConnectionFactory
{
    System.Threading.Tasks.Task<System.Data.Common.DbConnection> OpenAsync(
        System.Threading.CancellationToken ct = default
    );
}

public sealed class ConnectionFactory 
    : IDbConnectionFactory
{
    private readonly string m_connectionString;

    public ConnectionFactory(string connectionString)
    {
        this.m_connectionString = connectionString;
    }

    public async System.Threading.Tasks.Task<System.Data.Common.DbConnection> OpenAsync(
        System.Threading.CancellationToken ct = default
    )
    {
        // System.Data.Common.DbConnection conn = new Npgsql.NpgsqlConnection(this.m_connectionString);
        System.Data.Common.DbConnection conn = new Microsoft.Data.SqlClient.SqlConnection (this.m_connectionString);

        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync(ct);

        return conn;
    }
}
