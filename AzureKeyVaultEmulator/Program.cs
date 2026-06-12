
namespace AzureKeyVaultEmulator;

using AzureKeyVaultEmulator.Keys.Endpoints; // for MapKeyEndpoints
using AzureKeyVaultEmulator.Secrets.Endpoints; // for MapSecretEndpoints
using Microsoft.AspNetCore.Builder; // Use*
using Microsoft.Extensions.Configuration; // for GetConnectionString
using Microsoft.Extensions.DependencyInjection; // for Add*, Configure*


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
                return userSecretsAttribute.UserSecretsId;
        } // Next attribute 

        // Return null if no attribute was found
        return null;
    } // End Function GetUserSecretsId 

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
    } // End Sub CreateUserSecretsFolder 

    internal static async System.Threading.Tasks.Task<int> Main(string[] args)
    {
        CreateUserSecretsFolder();

        Microsoft.AspNetCore.Builder.WebApplicationBuilder builder = Microsoft.AspNetCore.Builder.WebApplication.CreateBuilder(args);



        // if (Microsoft.Extensions.Hosting.HostEnvironmentEnvExtensions.IsDevelopment(builder.Environment))
        builder.Configuration.AddUserSecrets<Program>();

        // builder.Configuration.AddJsonFile("appsettings.json");
        // builder.Configuration.AddJsonFile("extra.json", optional: true);


        builder.Configuration.AddSystemdCredentials(
            delegate (SystemdCredentialsConfigurationSource options)
            {
                options.KeyMapper = delegate (string credentialName)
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
        string connectionString = builder.Configuration.GetConnectionString("Postgres")
        // string connectionString = builder.Configuration.GetConnectionString("MS")
            ?? throw new System.InvalidOperationException("Missing 'ConnectionStrings:Postgres' in appsettings.");

        builder.Services.AddSingleton<Data.IDbConnectionFactory>(
         _ => new Data.ConnectionFactory(connectionString));

        // AppContextResolver is Scoped so it caches app_id per request
        builder.Services.AddScoped<Data.IAppContextResolver, Data.AppContextResolver>();

        // ── Application services ──────────────────────────────────────────────────────
        builder.Services.AddHttpContextAccessor();

        builder.Services.AddScoped<
            Keys.Services.IKeyVaultKeyService,
            Keys.Services.KeyVaultKeyService>()
        ;

        builder.Services.AddScoped<
            Secrets.Services.IKeyVaultSecretService,
            Secrets.Services.KeyVaultSecretService
            >()
        ;

        // Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerHandler

        // ── Authentication (JWT validation intentionally disabled for emulator) ────────
        builder.Services
            .AddAuthentication(ApiTokenAuthHandler.AuthenticationScheme)
            .AddApiTokenAuthentication(
                delegate (ApiTokenAuthHandlerOptions o)
                { }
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

        builder.Services.AddSwaggerGen(SwaggerConfig.ConfigureSwaggerGenService);

        // ═════════════════════════════════════════════════════════════════════════════

        Microsoft.AspNetCore.Builder.WebApplication app = builder.Build();

        app.UseExceptionHandler(
            new Microsoft.AspNetCore.Builder.ExceptionHandlerOptions()
            {
                // ExceptionHandlingPath = "/error",
                // AllowStatusCode404Response = true, // optional
                ExceptionHandler = ErrorHandler.HandleError
            }
        );

        if (Microsoft.Extensions.Hosting.HostEnvironmentEnvExtensions.IsDevelopment(app.Environment))
        {
            app.UseSwagger();
            app.UseSwaggerUI(SwaggerConfig.ConfigureSwaggerUI);
        }

        app.UseHttpsRedirection();

#if true
        app.UseDefaultFiles(
            new Microsoft.AspNetCore.Builder.DefaultFilesOptions() { 
            DefaultFileNames = new string[] { "index.htm", "index.html" }
        });
        app.UseStaticFiles();
#endif 

        app.UseRouting();

        app.UseAuthentication();
        app.UseAuthorization();

        // ── Endpoints ─────────────────────────────────────────────────────────────────
        app.MapKeyEndpoints();
        app.MapSecretEndpoints();

        // Redirect root path to Swagger UI
        app.MapGet("/", 
            delegate ()
            {
                return Microsoft.AspNetCore.Http.Results.Redirect("/swagger/index.html");
            }
        );

        await app.RunAsync();

        return 0;
    } // End Task Main 
   

} // End Class Program 
