# Azure KeyVault Emulator

ASP.NET Core 9 **Minimal APIs** rewrite of the original controller-based emulator,
backed by **PostgreSQL** (Npgsql + Dapper) with a **multi-tenant / multi-application** schema.

---

## Project layout

```
AzureKeyVaultEmulator/
├── Program.cs                         # Top-level bootstrap (no Startup class)
├── appsettings.json
├── vault_schema.sql                   # Run once against your Postgres DB
│
├── Data/
│   ├── DbConnectionFactory.cs         # IDbConnectionFactory / NpgsqlConnectionFactory
│   └── AppContextResolver.cs          # Resolves app_id from tenant+app slugs
│
├── Keys/
│   ├── Constants/EncryptionAlgorithms.cs
│   ├── Factories/RsaKeyFactory.cs
│   ├── Models/
│   │   ├── KeyModels.cs               # CreateKeyModel, KeyResponse, etc.
│   │   └── JsonWebKeyModel.cs         # JWK with RSA crypto + DB hydration
│   ├── Services/KeyVaultKeyService.cs
│   └── Endpoints/KeyEndpoints.cs      # Minimal API route registrations
│
└── Secrets/
    ├── Models/SecretModels.cs
    ├── Services/KeyVaultSecretService.cs
    └── Endpoints/SecretEndpoints.cs
```

---

## Database setup

```bash
psql -U postgres -c "CREATE DATABASE keyvault_emulator;"
psql -U postgres -d keyvault_emulator -f vault_schema.sql
```

The schema seeds a **`local`** tenant with a **`default`** application automatically.

### Multi-tenant usage

To add more tenants / applications, insert rows directly:

```sql
INSERT INTO tenants (tenant_slug, display_name) VALUES ('acme', 'Acme Corp');
INSERT INTO applications (tenant_id, app_slug, display_name)
    SELECT tenant_id, 'payments-vault', 'Payments Vault'
    FROM   tenants WHERE tenant_slug = 'acme';
```

Then point `appsettings.json` at the right pair:

```json
"Vault": {
  "TenantSlug": "acme",
  "AppSlug":    "payments-vault"
}
```

---

## Configuration (`appsettings.json`)

| Key | Description |
|-----|-------------|
| `ConnectionStrings:Postgres` | Npgsql connection string |
| `Vault:TenantSlug` | Slug of the active tenant (default: `local`) |
| `Vault:AppSlug` | Slug of the active application (default: `default`) |
| `Authentication:Issuer` | JWT issuer string (validation is disabled in the emulator) |

---

## API endpoints

All endpoints require `Authorization: Bearer <any-jwt>` (signature not validated).

### Keys

| Method | Path | Description |
|--------|------|-------------|
| `POST` | `/keys/{name}/create` | Create or rotate a key |
| `GET`  | `/keys/{name}` | Get latest version |
| `GET`  | `/keys/{name}/{version}` | Get specific version |
| `POST` | `/keys/{name}/{version}/encrypt` | Encrypt with key |
| `POST` | `/keys/{name}/{version}/decrypt` | Decrypt with key |

### Secrets

| Method | Path | Description |
|--------|------|-------------|
| `PUT`  | `/secrets/{name}` | Set / update a secret |
| `GET`  | `/secrets/{name}` | Get latest version |
| `GET`  | `/secrets/{name}/{version}` | Get specific version |

---

## Running

```bash
dotnet run --project AzureKeyVaultEmulator.csproj
```

Swagger UI available at `https://localhost:<port>/swagger` in Development.

---

## Notes

- **Versioning**: every Create/Set call creates a new version row and marks
  previous versions `is_latest = FALSE`, matching real Azure Key Vault behaviour.
- **RSA private key storage**: the private exponent `d` and CRT components are
  stored in `vault_keys.key_d …`. Encrypt them at rest if deploying beyond local dev.
- **JWT validation** is intentionally disabled (signature validator is a no-op)
  so the SDK can talk to the emulator without real AAD credentials. Re-enable in
  `Program.cs` when you're ready.
