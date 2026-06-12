
namespace AzureKeyVaultEmulator.Secrets.Endpoints;


using Microsoft.AspNetCore.Builder; // for Map*


public static class SecretEndpoints
{

    public static Microsoft.AspNetCore.Routing.IEndpointRouteBuilder MapSecretEndpoints(
        this Microsoft.AspNetCore.Routing.IEndpointRouteBuilder app
    )
    {
        // ── Set (PUT) secret ─────────────────────────────────────────────────
#if true  

        app.MapPut("/secrets/{name}", async (
                string name,
                Models.SetSecretModel body, 
                Services.IKeyVaultSecretService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            Models.SecretResponse result = await svc.SetSecretAsync(name, body, ct);
            return Microsoft.AspNetCore.Http.Results.Ok(result);
        }).RequireAuthorization();
#else
        // For debugging 
        app.MapPut("/secrets/{name}", async (
            string name,
            Microsoft.AspNetCore.Http.HttpContext ctx,
            Services.IKeyVaultSecretService svc,
            System.Threading.CancellationToken ct
            ) =>
        {
            if (ctx.Request.ContentLength == 0 || ctx.Request.ContentLength is null)
                return Microsoft.AspNetCore.Http.Results.BadRequest();

            // ctx.Request.EnableBuffering(); // by default, stream is non-searchable 
            using System.IO.StreamReader reader = new System.IO.StreamReader(
                  ctx.Request.Body
                , System.Text.Encoding.UTF8
                , detectEncodingFromByteOrderMarks: false
                // , leaveOpen: true // only with buffering - non-searchable 
            );

            // note: the ... is inside a string-value ... 
            // {"value":"Server=tcp:myserver.database.windows.net;Initial Catalog=mydb;..."}
            string rawBody = await reader.ReadToEndAsync(ct);
            // Debug output
            System.Console.WriteLine(rawBody);

            // string fn = @"D:\username\Downloads\azure_emulator\rawBody.txt";
            // await System.IO.File.WriteAllTextAsync(fn, rawBody, System.Text.Encoding.UTF8);

            System.Text.Json.JsonSerializerOptions options = new System.Text.Json.JsonSerializerOptions()
            {
                PropertyNameCaseInsensitive = true
            };


            // // Models.SetSecretModel? body = await ctx.Request.ReadFromJsonAsync<Models.SetSecretModel>(ct);
            // Models.SetSecretModel? body = await Microsoft.AspNetCore.Http.HttpRequestJsonExtensions.ReadFromJsonAsync<Models.SetSecretModel>(ctx.Request, ct);
            Models.SetSecretModel? body = System.Text.Json.JsonSerializer.Deserialize<Models.SetSecretModel>(rawBody, options);

            if (body is null)
                return Microsoft.AspNetCore.Http.Results.BadRequest();

            Models.SecretResponse result = await svc.SetSecretAsync(name, body, ct);
            return Microsoft.AspNetCore.Http.Results.Ok(result);
        }).RequireAuthorization();
#endif

        // ── Get secret (latest version) ──────────────────────────────────────
        app.MapGet("/secrets/{name}", async (
                string name,
                Services.IKeyVaultSecretService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            try
            {
                Models.SecretResponse? result = await svc.GetAsync(name, ct);
                return result is null ?
                      Microsoft.AspNetCore.Http.Results.NotFound()
                    : Microsoft.AspNetCore.Http.Results.Ok(result)
                ;
            }
            catch (System.Exception ex)
            {
                System.Console.WriteLine(ex.Message);
            }

            return Microsoft.AspNetCore.Http.Results.NotFound();
        }).RequireAuthorization();

        // ── Get secret (specific version) ────────────────────────────────────
        app.MapGet("/secrets/{name}/{version}", async (
                string name,
                string version,
                Services.IKeyVaultSecretService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            Models.SecretResponse? result = await svc.GetAsync(name, version, ct);
            return result is null ? 
                  Microsoft.AspNetCore.Http.Results.NotFound() 
                : Microsoft.AspNetCore.Http.Results.Ok(result)
            ;
        }).RequireAuthorization();


        // ── List secret (latest version) ──────────────────────────────────────
        app.MapGet("/secrets", async (
                Services.IKeyVaultSecretService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            PagedResponse<SecretListItem> result = await svc.ListAsync(ct);
            return Microsoft.AspNetCore.Http.Results.Ok(result);
        }).RequireAuthorization();



        // ── List secret (all version) ────────────────────────────────────

        app.MapGet("/secrets/{name}/versions", async (
                string name,
                Services.IKeyVaultSecretService svc,
                System.Threading.CancellationToken ct) =>
        {
            PagedResponse<SecretListItem> result = await svc.ListVersionsAsync(name, ct);
            return Microsoft.AspNetCore.Http.Results.Ok(result);
        }).RequireAuthorization();


        // DELETE 
        app.MapDelete("/secrets/{name}", async (
                string name,
                Services.IKeyVaultSecretService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            DeletedSecretResponse? result = await svc.DeleteAsync(name, ct);
            return result is null ? 
                  Microsoft.AspNetCore.Http.Results.NotFound() 
                : Microsoft.AspNetCore.Http.Results.Ok(result);
        }).RequireAuthorization();

        return app;
    }
}
