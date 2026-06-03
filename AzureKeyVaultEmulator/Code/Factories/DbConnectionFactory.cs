
namespace AzureKeyVaultEmulator.Data;

/// <summary>
/// Opens a fresh <see cref="NpgsqlConnection"/> on every call.
/// Register as Scoped or Transient; the caller is responsible for disposal.
/// </summary>
public interface IDbConnectionFactory
{
    System.Threading.Tasks.Task<System.Data.Common.DbConnection> OpenAsync(
        System.Threading.CancellationToken ct = default
    );
}

public sealed class NpgsqlConnectionFactory 
    : IDbConnectionFactory
{
    private readonly string _connectionString;

    public NpgsqlConnectionFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async System.Threading.Tasks.Task<System.Data.Common.DbConnection> OpenAsync(
        System.Threading.CancellationToken ct = default
    )
    {
        Npgsql.NpgsqlConnection conn = new Npgsql.NpgsqlConnection(_connectionString);
        if(conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync(ct);

        return conn;
    }
}
