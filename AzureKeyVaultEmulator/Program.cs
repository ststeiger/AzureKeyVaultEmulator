
namespace AzureKeyVaultEmulator;

using AzureKeyVaultEmulator.Data;
using AzureKeyVaultEmulator.Keys.Endpoints;
using AzureKeyVaultEmulator.Keys.Services;
using AzureKeyVaultEmulator.Secrets.Endpoints;
using AzureKeyVaultEmulator.Secrets.Services;

using Microsoft.AspNetCore.Builder; // Use*
using Microsoft.Extensions.Configuration; // for GetConnectionString
using Microsoft.Extensions.DependencyInjection; // for Add*, Configure*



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

internal class Program
{

    
    internal static string? GetUserSecretsId(System.Reflection.Assembly assembly)
    {
        // Get all custom attributes of the specified type
        // Needs assembly Microsoft.Extensions.Configuration.UserSecrets
        object[] attributes = assembly.GetCustomAttributes(
            typeof(Microsoft.Extensions.Configuration.UserSecrets.UserSecretsIdAttribute),
            true);

        // Iterate through the array manually
        foreach (object attribute in attributes)
        {
            if (attribute is Microsoft.Extensions.Configuration.UserSecrets.UserSecretsIdAttribute userSecretsAttribute)
            {
                return userSecretsAttribute.UserSecretsId;
            }
        }

        // Return null if no attribute was found
        return null;
    }

    // Windows: %APPDATA%\Microsoft\UserSecrets\AzureKeyVault\secrets.json
    // aka 
    // C:\Users\<username>\AppData\Roaming\Microsoft\UserSecrets\AzureKeyVault\secrets.json

    // Linux/Unix: 
    // ~/.microsoft/usersecrets/my-id/
    // e.g. /var/www/.microsoft/usersecrets/<UserSecretsId>/secrets.json
    // What's the home-directory of www-data ? 
    // getent passwd www-data
    // www-data:x:33:33:www-data:/var/www:/usr/sbin/nologin
    // ==> home-directory is /var/www
    // Note: The “home directory” in /etc/passwd is just a string. 
    // It does not guarantee that /var/www actually exists.
    // It only declares it as the home directory in the system account database.
    // sudo mkdir -p /var/www
    // sudo chown -R www-data:www-data /var/www
    // sudo chmod 755 /var/www
    // This means:
    //   - owner (www-data) → read/write/execute
    //   - others → read/execute
    internal static void CreateUserSecretsFolder()
    {
        string secretFolderPath;
        string userSecretsId = GetUserSecretsId(typeof(Program).Assembly) ?? "YOUR_USER_SECRETS_ID";

        if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows))
        {
            // Windows: %APPDATA%\Microsoft\UserSecrets
            string appData = System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData);
            secretFolderPath = System.IO.Path.Combine(appData, "Microsoft", "UserSecrets", userSecretsId);
        }
        else
        {
            // Linux/macOS: ~/.microsoft/usersecrets
            string homeDir = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
            secretFolderPath = System.IO.Path.Combine(homeDir, ".microsoft", "usersecrets", userSecretsId);
        }

        if (System.IO.Directory.Exists(secretFolderPath))
        {
            System.Console.WriteLine($"Secrets directory found at: {secretFolderPath}");
        }
        else
        {
            try
            {
                System.IO.Directory.CreateDirectory(secretFolderPath);
            }
            catch (System.Exception)
            {
                System.Console.WriteLine("Couldn't create UserSecrets folder - ignoring error.");
            }
        }
    }

    internal static async System.Threading.Tasks.Task<int> Main(string[] args)
    {
        CreateUserSecretsFolder();

        Microsoft.AspNetCore.Builder.WebApplicationBuilder builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder(args);



        // if (Microsoft.Extensions.Hosting.HostEnvironmentEnvExtensions.IsDevelopment(builder.Environment))
        builder.Configuration.AddUserSecrets<Program>();

        // builder.Configuration.AddJsonFile("appsettings.json");
        // builder.Configuration.AddJsonFile("extra.json", optional: true);


        builder.Configuration.AddSystemdCredentials(
            delegate(SystemdCredentialsConfigurationSource options)
            {
                options.KeyMapper = delegate(string credentialName)
                {
                    string normalizedName = credentialName.ToLowerInvariant();

                    switch (normalizedName)
                    {
                        case "pg_connection":
                            return $"ConnectionStrings:pg:{System.Environment.MachineName}";
                        case "jwt_key":
                            return "Jwt:SecretKey";
                        case "logging_credentials":
                            return "Logging:ApiKey";
                        default:
                            return credentialName;
                    }
                };
            }
        );

        bool isWindows = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows);

        bool usesIIS = (isWindows && System.Environment.GetEnvironmentVariable("APP_POOL_ID") is string) ? true : false;
        bool useKestrel = usesIIS ? false : true;

        // this is wrong - i can use kestrel on windows
        if (useKestrel)
            builder.Configuration.AddJsonFile("hosting.json", optional: true, reloadOnChange: true);



        // ── JSON nm:_;─────────────────────────────────────────────────────────────────────
        builder.Services.ConfigureHttpJsonOptions(o =>
            o.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        );

        // Register IHttpContextAccessor
        builder.Services.AddHttpContextAccessor();


        // ── Database ─────────────────────────────────────────────────────────────────
        // string connectionString = builder.Configuration.GetConnectionString("Postgres")
        string connectionString = builder.Configuration.GetConnectionString("MS")
            ?? throw new System.InvalidOperationException("Missing 'ConnectionStrings:Postgres' in appsettings.");

        builder.Services.AddSingleton<IDbConnectionFactory>(
         _ => new ConnectionFactory(connectionString));
        
        // AppContextResolver is Scoped so it caches app_id per request
        builder.Services.AddScoped<IAppContextResolver, AppContextResolver>();

        // ── Application services ──────────────────────────────────────────────────────
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<IKeyVaultKeyService, KeyVaultKeyService>();
        builder.Services.AddScoped<IKeyVaultSecretService, KeyVaultSecretService>();

        // Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerHandler

        // ── Authentication (JWT validation intentionally disabled for emulator) ────────
        builder.Services
            .AddAuthentication(ApiTokenAuthHandler.AuthenticationScheme)
            .AddApiTokenAuthentication(
                delegate(ApiTokenAuthHandlerOptions o) 
                {}
            )
        /*
        .AddAuthentication(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme, options =>
        {
            string issuer = builder.Configuration["Authentication:Issuer"] ?? "https://localhost:5001/";
            
            options.TokenValidationParameters =
                new Microsoft.IdentityModel.Tokens.TokenValidationParameters()
                {
                    ValidIssuer = issuer,
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = false,
                    RequireSignedTokens = false,
                    ValidateIssuerSigningKey = false,
                    TryAllIssuerSigningKeys = false,
                    SignatureValidator = (token, _) => new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(token)


                }
            ;

            options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents()
            {
                OnChallenge = ctx =>
                {
                    string[] parts = ctx.Request.Host.ToString().Split('.', 2);
                    string scope = $"https://{parts[^1]}/.default";
                    ctx.Response.Headers.Remove("WWW-Authenticate");
                    ctx.Response.Headers["WWW-Authenticate"] =
                        $"Bearer authorization=\"{issuer}foo/bar\", " +
                        $"scope=\"{scope}\", resource=\"https://vault.azure.net\"";
                    return System.Threading.Tasks.Task.CompletedTask;
                }
            };
        })
        */
        ;

        builder.Services.AddAuthorization();

        // ── Swagger / OpenAPI ─────────────────────────────────────────────────────────
        builder.Services.AddEndpointsApiExplorer();
        
        builder.Services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo()
            {
                Title = "Azure KeyVault Emulator",
                Version = "v1"
            });
            c.AddSecurityDefinition("JWT", new Microsoft.OpenApi.Models.OpenApiSecurityScheme()
            {
                Name = "Authorization",
                In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
                Scheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme,
                Description = "JWT Bearer token. Use any valid-looking JWT – signature validation is disabled."
            });
            c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement()
            {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme()
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference()
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "JWT"
                }
            },
            System.Array.Empty<string>()
        }
            });
        });

        // ═════════════════════════════════════════════════════════════════════════════

        Microsoft.AspNetCore.Builder.WebApplication app = builder.Build();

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



        // Error handling 
        app.UseExceptionHandler(exceptionHandlerApp =>
        {
            exceptionHandlerApp.Run(
                async delegate(Microsoft.AspNetCore.Http.HttpContext context)
                {
                    context.Response.StatusCode = 500;
                    context.Response.ContentType = "application/json";

                    // You can access the exception details here if needed:
                    Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature? 
                        pathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics
                        .IExceptionHandlerPathFeature>()
                    ;

                    await Microsoft.AspNetCore.Http.HttpResponseJsonExtensions
                        .WriteAsJsonAsync(
                        context.Response,
                        new
                        {
                            error = "An internal server error occurred.",
                            message = "The emulator encountered an unexpected condition.", 
                            errorDetails = pathFeature?.Error.ToString()
                        }
                    );
                }
            );
        });


        if (Microsoft.Extensions.Hosting.HostEnvironmentEnvExtensions.IsDevelopment(app.Environment))
        {
            app.UseSwagger();
            app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Azure KeyVault Emulator v1"));
        }

        app.UseHttpsRedirection();

        app.UseAuthentication();
        app.UseAuthorization();

        // ── Endpoints ─────────────────────────────────────────────────────────────────
        app.MapKeyEndpoints();
        app.MapSecretEndpoints();

        await app.RunAsync();

        return 0;
    } // End Task Main 

} // End Class Program 
