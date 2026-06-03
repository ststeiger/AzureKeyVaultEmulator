
namespace AzureKeyVaultEmulator;

using Dapper;
//using Microsoft.Extensions.Logging;

public class ApiTokenAuthHandlerOptions
    : Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions
{ }


public sealed class ApiTokenAuthHandler
    : Microsoft.AspNetCore.Authentication.AuthenticationHandler<
        ApiTokenAuthHandlerOptions
        >
{
    private readonly Data.IDbConnectionFactory _db;

    public const string AuthenticationScheme = "ApiToken";


    public static void foo(System.Security.Claims.ClaimsPrincipal user)
    {
        // How to see the DB encoding ? 
        // SHOW server_encoding;

        // You can also check the encoding of all databases:
        // SELECT datname, pg_encoding_to_char(encoding) FROM pg_database;

        // Find encoding of current DB
        // SELECT current_database(), pg_encoding_to_char(encoding) FROM pg_database
        // WHERE datname = current_database(); 

        user.FindFirst("tenant_slug");
        user.IsInRole("admin");
    }


    private sealed record ApiTokenLookupResult(
        long app_id,
        string app_slug,
        long tenant_id,
        string tenant_slug
    );

    // if i ever need non-positional-encoded
    public sealed class ApiTokenLookupResult1
    {
        public long app_id { get; init; }
        public string app_slug { get; init; } = default!;
        public long tenant_id { get; init; }
        public string tenant_slug { get; init; } = default!;
    }


    public ApiTokenAuthHandler(
        Data.IDbConnectionFactory db,
        Microsoft.Extensions.Options.IOptionsMonitor<ApiTokenAuthHandlerOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder
    )
        : base(options, logger, encoder)
    {
        _db = db;
    }


    private sealed record ApiTokenQueryParams(string Token);

    protected override async System.Threading.Tasks.Task<
            Microsoft.AspNetCore.Authentication.AuthenticateResult
        >
        HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization",
            out Microsoft.Extensions.Primitives.StringValues authHeader
        )
            || !authHeader.ToString().StartsWith("Bearer ", System.StringComparison.OrdinalIgnoreCase))
        {
            return Microsoft.AspNetCore.Authentication.AuthenticateResult.Fail("No token.");
        }

        try
        {

            string authHeaderValue = authHeader.ToString();
            string token = authHeaderValue.Substring("Bearer ".Length).Trim();

            using System.Data.Common.DbConnection conn = await _db.OpenAsync();

            ApiTokenLookupResult? row = await conn.QuerySingleOrDefaultAsync<ApiTokenLookupResult>(
                """
                SELECT a.app_id, a.app_slug, ten.tenant_id, ten.tenant_slug
                FROM api_tokens AS tok
                JOIN applications AS a
                    ON a.app_id = tok.app_id
                JOIN tenants AS ten 
                    ON ten.tenant_id = a.tenant_id
                WHERE tok.token_hash = encode(sha256(@Token::bytea), 'hex')
                AND (tok.expires_at IS NULL OR tok.expires_at > CURRENT_TIMESTAMP)
                """,
                new ApiTokenQueryParams(token)
            );

            if (row is null)
                return Microsoft.AspNetCore.Authentication.AuthenticateResult.Fail(
                    "Invalid or expired token."
                );


            System.Security.Claims.Claim[] claims = new System.Security.Claims.Claim[]
            {
                new System.Security.Claims.Claim("app_id", row.app_id.ToString()),
                new System.Security.Claims.Claim("app_slug", row.app_slug),
                new System.Security.Claims.Claim("tenant_id", row.tenant_id.ToString()),
                new System.Security.Claims.Claim("tenant_slug", row.tenant_slug),
            };

            Microsoft.AspNetCore.Authentication.AuthenticationTicket ticket =
                new Microsoft.AspNetCore.Authentication.AuthenticationTicket(
                new System.Security.Claims.ClaimsPrincipal(
                    new System.Security.Claims.ClaimsIdentity(claims, Scheme.Name)
                ),
                Scheme.Name
            );

            return Microsoft.AspNetCore.Authentication.AuthenticateResult.Success(ticket);
        }
        catch (System.Exception ex)
        {
            return Microsoft.AspNetCore.Authentication.AuthenticateResult.Fail(
                    "Error looking up token. " + ex.Message
                );
        }

    }

    protected override System.Threading.Tasks.Task HandleChallengeAsync(
        Microsoft.AspNetCore.Authentication.AuthenticationProperties properties
    )
    {
        // Response.StatusCode = 401;
        //Response.Headers["WWW-Authenticate"] = "Bearer";
        //return System.Threading.Tasks.Task.CompletedTask;

        string[] requestHostSplit = this.Context.Request.Host.ToString().Split(".", 2);
        string scope = $"https://{requestHostSplit[^1]}/.default";

        this.Context.Response.StatusCode = 401;  // ← this was missing
        this.Context.Response.Headers.Remove("WWW-Authenticate");
        this.Context.Response.Headers["WWW-Authenticate"] = $"Bearer authorization=\"https://localhost:5001/foo/bar\", scope=\"{scope}\", resource=\"https://vault.azure.net\"";
        return System.Threading.Tasks.Task.CompletedTask;
    }
}




/// Extension methods to configure JWT bearer authentication.
/// </summary>
public static class ApiTokenAuthenticationBearerExtensions
{
    /// <summary>
    /// Enables JWT-bearer authentication using the default scheme <see cref="JwtBearerDefaults.AuthenticationScheme"/>.
    /// <para>
    /// JWT bearer authentication performs authentication by extracting and validating a JWT token from the <c>Authorization</c> request header.
    /// </para>
    /// </summary>
    /// <param name="builder">The <see cref="AuthenticationBuilder"/>.</param>
    /// <returns>A reference to <paramref name="builder"/> after the operation has completed.</returns>
    public static Microsoft.AspNetCore.Authentication.AuthenticationBuilder AddApiTokenAuthentication(
        this Microsoft.AspNetCore.Authentication.AuthenticationBuilder builder
    )
        => builder.AddApiTokenAuthentication(ApiTokenAuthHandler.AuthenticationScheme, _ => { });

    /// <summary>
    /// Enables JWT-bearer authentication using a pre-defined scheme.
    /// <para>
    /// JWT bearer authentication performs authentication by extracting and validating a JWT token from the <c>Authorization</c> request header.
    /// </para>
    /// </summary>
    /// <param name="builder">The <see cref="AuthenticationBuilder"/>.</param>
    /// <param name="authenticationScheme">The authentication scheme.</param>
    /// <returns>A reference to <paramref name="builder"/> after the operation has completed.</returns>
    public static Microsoft.AspNetCore.Authentication.AuthenticationBuilder AddApiTokenAuthentication(
        this Microsoft.AspNetCore.Authentication.AuthenticationBuilder builder, string authenticationScheme)
        => builder.AddApiTokenAuthentication(authenticationScheme, _ => { });

    /// <summary>
    /// Enables JWT-bearer authentication using the default scheme <see cref="JwtBearerDefaults.AuthenticationScheme"/>.
    /// <para>
    /// JWT bearer authentication performs authentication by extracting and validating a JWT token from the <c>Authorization</c> request header.
    /// </para>
    /// </summary>
    /// <param name="builder">The <see cref="AuthenticationBuilder"/>.</param>
    /// <param name="configureOptions">A delegate that allows configuring <see cref="ApiTokenAuthHandlerOptions"/>.</param>
    /// <returns>A reference to <paramref name="builder"/> after the operation has completed.</returns>
    public static Microsoft.AspNetCore.Authentication.AuthenticationBuilder AddApiTokenAuthentication(
        this Microsoft.AspNetCore.Authentication.AuthenticationBuilder builder,
        System.Action<ApiTokenAuthHandlerOptions> configureOptions
    )
        => builder.AddApiTokenAuthentication(ApiTokenAuthHandler.AuthenticationScheme, configureOptions);

    /// <summary>
    /// Enables JWT-bearer authentication using the specified scheme.
    /// <para>
    /// JWT bearer authentication performs authentication by extracting and validating a JWT token from the <c>Authorization</c> request header.
    /// </para>
    /// </summary>
    /// <param name="builder">The <see cref="AuthenticationBuilder"/>.</param>
    /// <param name="authenticationScheme">The authentication scheme.</param>
    /// <param name="configureOptions">A delegate that allows configuring <see cref="ApiTokenAuthHandlerOptions"/>.</param>
    /// <returns>A reference to <paramref name="builder"/> after the operation has completed.</returns>
    public static Microsoft.AspNetCore.Authentication.AuthenticationBuilder AddApiTokenAuthentication(
        this Microsoft.AspNetCore.Authentication.AuthenticationBuilder builder,
        string authenticationScheme,
        System.Action<ApiTokenAuthHandlerOptions> configureOptions
    )
        => builder.AddApiTokenAuthentication(authenticationScheme, displayName: null, configureOptions: configureOptions);

    /// <summary>
    /// Enables JWT-bearer authentication using the specified scheme.
    /// <para>
    /// JWT bearer authentication performs authentication by extracting and validating a JWT token from the <c>Authorization</c> request header.
    /// </para>
    /// </summary>
    /// <param name="builder">The <see cref="AuthenticationBuilder"/>.</param>
    /// <param name="authenticationScheme">The authentication scheme.</param>
    /// <param name="displayName">The display name for the authentication handler.</param>
    /// <param name="configureOptions">A delegate that allows configuring <see cref="ApiTokenAuthHandlerOptions"/>.</param>
    /// <returns>A reference to <paramref name="builder"/> after the operation has completed.</returns>
    public static Microsoft.AspNetCore.Authentication.AuthenticationBuilder AddApiTokenAuthentication(
        this Microsoft.AspNetCore.Authentication.AuthenticationBuilder builder,
        string authenticationScheme,
        string? displayName,
        System.Action<ApiTokenAuthHandlerOptions> configureOptions
    )
    {
        return builder.AddScheme<ApiTokenAuthHandlerOptions, ApiTokenAuthHandler>(
            authenticationScheme, displayName, configureOptions
        );
    }
}
