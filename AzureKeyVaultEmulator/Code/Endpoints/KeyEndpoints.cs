
namespace AzureKeyVaultEmulator.Keys.Endpoints;

using AzureKeyVaultEmulator.Keys.Models;
using AzureKeyVaultEmulator.Keys.Services;
using Microsoft.AspNetCore.Builder; // for Map*


public static class KeyEndpoints
{
    public static Microsoft.AspNetCore.Routing.IEndpointRouteBuilder 
        MapKeyEndpoints(
        this Microsoft.AspNetCore.Routing.IEndpointRouteBuilder app
    )
    {
        // ── Create key ───────────────────────────────────────────────────────
        app.MapPost("/keys/{name}/create", async (
                string name,
                CreateKeyModel body,
                IKeyVaultKeyService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            KeyResponse result = await svc.CreateKeyAsync(name, body, ct);
            return Microsoft.AspNetCore.Http.Results.Ok(result);
        }).RequireAuthorization();

        // ── Get key (latest version) ─────────────────────────────────────────
        app.MapGet("/keys/{name}", async (
                string name,
                IKeyVaultKeyService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            KeyResponse? result = await svc.GetAsync(name, ct);
            return result is null ? 
                  Microsoft.AspNetCore.Http.Results.NotFound() 
                : Microsoft.AspNetCore.Http.Results.Ok(result)
            ;
        }).RequireAuthorization();

        // ── Get key (specific version) ───────────────────────────────────────
        app.MapGet("/keys/{name}/{version}", async (
                string name,
                string version,
                IKeyVaultKeyService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            KeyResponse? result = await svc.GetAsync(name, version, ct);
            return result is null ?
                  Microsoft.AspNetCore.Http.Results.NotFound() 
                : Microsoft.AspNetCore.Http.Results.Ok(result)
            ;
        }).RequireAuthorization();


        app.MapGet("/keys", async (
            IKeyVaultKeyService svc,
            System.Threading.CancellationToken ct
        ) =>
        {
            PagedResponse<KeyListItem> result = await svc.ListAsync(ct);
            return Microsoft.AspNetCore.Http.Results.Ok(result);
        }).RequireAuthorization();

        app.MapGet("/keys/{name}/versions", async (
                string name,
                IKeyVaultKeyService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            PagedResponse<KeyListItem> result = await svc.ListVersionsAsync(name, ct);
            return Microsoft.AspNetCore.Http.Results.Ok(result);
        }).RequireAuthorization();


        // DELETE
        app.MapDelete("/keys/{name}", async (
            string name,
            IKeyVaultKeyService svc,
            System.Threading.CancellationToken ct
        ) =>
        {
            DeletedKeyResponse? result = await svc.DeleteAsync(name, ct);
            return result is null ? 
                  Microsoft.AspNetCore.Http.Results.NotFound() 
                : Microsoft.AspNetCore.Http.Results.Ok(result);
        }).RequireAuthorization();


        // ── Encrypt ──────────────────────────────────────────────────────────
        app.MapPost("/keys/{name}/{version}/encrypt", async (
                string name,
                string version,
                KeyOperationParameters body,
                IKeyVaultKeyService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            try
            {
                KeyOperationResult result = await svc.EncryptAsync(name, version, body, ct);
                return Microsoft.AspNetCore.Http.Results.Ok(result);
            }
            catch (System.Collections.Generic.KeyNotFoundException)
            {
                return Microsoft.AspNetCore.Http.Results.NotFound();
            }
        }).RequireAuthorization();

        // ── Decrypt ──────────────────────────────────────────────────────────
        app.MapPost("/keys/{name}/{version}/decrypt", async (
                string name,
                string version,
                KeyOperationParameters body,
                IKeyVaultKeyService svc,
                System.Threading.CancellationToken ct
        ) =>
        {
            try
            {
                KeyOperationResult result = await svc.DecryptAsync(name, version, body, ct);
                return Microsoft.AspNetCore.Http.Results.Ok(result);
            }
            catch (System.Collections.Generic.KeyNotFoundException)
            {
                return Microsoft.AspNetCore.Http.Results.NotFound();
            }
        }).RequireAuthorization();

        return app;
    }
}
