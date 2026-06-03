
namespace AzureKeyVaultEmulator;


public class SystemdCredentialsConfigurationSource 
    : Microsoft.Extensions.Configuration.IConfigurationSource
{
    /// <summary>
    /// Override the credentials directory (useful for testing).
    /// Defaults to CREDENTIALS_DIRECTORY env var.
    /// </summary>
    public string? CredentialsDirectory { get; set; }

    /// <summary>
    /// Maps a credential filename to an IConfiguration key.
    /// e.g. "pg_connection" -> "ConnectionStrings:pg:{machinename}"
    /// </summary>
    public System.Func<string, string>? KeyMapper { get; set; }

    public Microsoft.Extensions.Configuration.IConfigurationProvider Build(
        Microsoft.Extensions.Configuration.IConfigurationBuilder builder
    )
    {
        return new SystemdCredentialsConfigurationProvider(this);
    }


}