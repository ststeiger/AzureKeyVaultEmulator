
namespace AzureKeyVaultEmulator.Trash;

using Microsoft.Extensions.Configuration;


public class AuthenticationSettings
{
    public string? ApiKey { get; set; }
    public int TimeoutSeconds { get; set; }
}

public class ApiSettings
{
    public string? BaseUrl { get; set; }
    public int RetryCount { get; set; }
    public AuthenticationSettings? Authentication { get; set; }
}


public class Howto
{

    public static void WorkWithConfig(
        Microsoft.AspNetCore.Builder.WebApplication app
    )
    {

        // Simple nested value
        string? baseUrl = app.Configuration["ApiSettings:BaseUrl"];

        // Deep nested value
        string? apiKey = app.Configuration["ApiSettings:Authentication:ApiKey"];

        // Connection string
        string? defaultConnection = app.Configuration["ConnectionStrings:DefaultConnection"];

        System.Console.WriteLine($"BaseUrl: {baseUrl}");
        System.Console.WriteLine($"ApiKey: {apiKey}");
        System.Console.WriteLine($"Connection: {defaultConnection}");



        ApiSettings? apiSettings = app.Configuration
            .GetSection("ApiSettings")
            .Get<ApiSettings>()
        ;

        System.Console.WriteLine(apiSettings?.Authentication?.ApiKey);
    }

}
