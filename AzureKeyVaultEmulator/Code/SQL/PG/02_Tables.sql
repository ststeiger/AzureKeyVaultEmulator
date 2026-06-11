-- ============================================================
--  Azure KeyVault Emulator – Multi-Tenant / Multi-App Schema
-- ============================================================

DROP TABLE IF EXISTS dbo.vault_secrets; 
DROP TABLE IF EXISTS dbo.vault_keys; 
DROP TABLE IF EXISTS dbo.api_tokens; 
DROP TABLE IF EXISTS dbo.applications; 
DROP TABLE IF EXISTS dbo.tenants; 




-- 1. Tenants
CREATE TABLE IF NOT EXISTS tenants 
(
     tenant_id bigserial PRIMARY KEY 
    ,tenant_slug national character varying(128) NOT NULL UNIQUE -- e.g. "contoso" 
    ,display_name national character varying(255) 
    ,created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP 
); 

-- 2. Applications (N per tenant)
CREATE TABLE IF NOT EXISTS applications 
(
     app_id bigserial PRIMARY KEY 
    ,tenant_id bigint NOT NULL REFERENCES tenants(tenant_id) ON DELETE CASCADE 
    ,app_slug national character varying(128) NOT NULL -- e.g. "my-vault" 
    ,display_name national character varying(255) 
    ,created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP 
    ,CONSTRAINT uq_app_per_tenant UNIQUE (tenant_id, app_slug) 
); 

-- 3. Keys  (one row per name+version combination)
CREATE TABLE IF NOT EXISTS vault_keys 
(
     "key_id" bigserial PRIMARY KEY 
    ,key_app_id bigint NOT NULL REFERENCES applications(app_id) ON DELETE CASCADE 
    ,"key_name" national character varying(255) NOT NULL 
    ,key_version national character varying(255) NOT NULL 
    ,key_type national character varying(50)  NOT NULL 
    ,key_identifier text NOT NULL        -- full URI returned to clients
    -- RSA / EC components stored as base64url strings
    ,key_n           text     -- RSA modulus
    ,key_e           text     -- RSA public exponent
    ,key_d           text     -- RSA private exponent  (sensitive)
    ,key_p           text 
    ,key_q           text 
    ,key_dp          text 
    ,key_dq          text 
    ,key_qi          text 
    ,key_crv         text     -- EC curve name
    ,key_x           text     -- EC x coord
    ,key_y           text     -- EC y coord
    ,key_size        INT 
    ,key_operations  jsonb 
    ,key_attributes  jsonb 
    ,key_tags        jsonb 
    ,key_is_latest boolean     NOT NULL DEFAULT true 
    ,key_created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP 
    ,key_updated_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP 
    ,key_deleted_at timestamptz NULL 
    ,CONSTRAINT uq_key_version UNIQUE (key_app_id , key_name, key_version) 
);

-- 4. Secrets  (one row per name+version combination)
CREATE TABLE IF NOT EXISTS vault_secrets 
(
     secret_id bigserial PRIMARY KEY 
    ,secret_app_id bigint NOT NULL REFERENCES applications(app_id) ON DELETE CASCADE 
    ,secret_name national character varying(255) NOT NULL 
    ,secret_version national character varying(255) NOT NULL 
    ,secret_identifier text NOT NULL -- full URI returned to clients
    ,secret_value text NOT NULL -- store encrypted at rest if desired
    ,secret_content_type national character varying(100) 
    ,secret_attributes jsonb 
    ,secret_tags jsonb 
    ,secret_is_latest boolean NOT NULL DEFAULT true 
    ,secret_created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP 
    ,secret_deleted_at timestamptz NULL 
    ,CONSTRAINT uq_secret_version UNIQUE (secret_app_id, secret_name, secret_version) 
);




-- 5. JWT:
CREATE TABLE IF NOT EXISTS api_tokens 
(
     token_id   bigserial PRIMARY KEY 
    ,app_id     bigint      NOT NULL REFERENCES applications(app_id) ON DELETE CASCADE 
    ,token_hash text        NOT NULL UNIQUE 
    ,label      national character varying(100) 
    ,expires_at timestamptz 
    ,created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP 
); 




-- ── Indexes ────────────────────────────────────────────────
CREATE INDEX IF NOT EXISTS idx_keys_app_name    ON vault_keys   (key_app_id, key_name);
CREATE INDEX IF NOT EXISTS idx_keys_latest      ON vault_keys   (key_app_id, key_name, key_is_latest);
CREATE INDEX IF NOT EXISTS idx_secrets_app_name ON vault_secrets(secret_app_id, secret_name);
CREATE INDEX IF NOT EXISTS idx_secrets_latest   ON vault_secrets(secret_app_id, secret_name, secret_is_latest);


-- ── Seed: default tenant + app so the emulator works out of the box ─
INSERT INTO tenants  (tenant_slug, display_name) 
VALUES ('local', 'Local Dev Tenant');


INSERT INTO applications (tenant_id, app_slug, display_name)
SELECT tenant_id, 'default', 'Default Vault'
FROM tenants WHERE tenant_slug = 'local';


INSERT INTO api_tokens (app_id, token_hash, label) 
VALUES 
(
     1 
    ,encode(sha256('eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyLCJleHAiOjE4OTAyMzkwMjIsImlzcyI6Imh0dHBzOi8vbG9jYWxob3N0OjUwMDEvIn0.bHLeGTRqjJrmIJbErE-1Azs724E5ibzvrIc-UQL6pws'::bytea), 'hex') 
    ,'dev' 
); 
