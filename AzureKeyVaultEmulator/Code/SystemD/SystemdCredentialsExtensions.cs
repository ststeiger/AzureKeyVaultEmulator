
namespace AzureKeyVaultEmulator
{
    
    public static class SystemdCredentialsExtensions
    {
        public static Microsoft.Extensions.Configuration.IConfigurationBuilder 
            AddSystemdCredentials(
                this Microsoft.Extensions.Configuration.IConfigurationBuilder builder,
                System.Action<SystemdCredentialsConfigurationSource>? configure = null
        )
        {
            SystemdCredentialsConfigurationSource source = new SystemdCredentialsConfigurationSource();
            configure?.Invoke(source);
            return builder.Add(source);
        }
    }

}
