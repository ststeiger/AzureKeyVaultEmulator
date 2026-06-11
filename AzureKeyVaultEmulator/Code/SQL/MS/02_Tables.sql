
-- SELECT 'DROP TABLE IF EXISTS ' + TABLE_SCHEMA + '.' + TABLE_NAME + '; ' FROM INFORMATION_SCHEMA.TABLES 

DROP TABLE IF EXISTS dbo.vault_secrets; 
DROP TABLE IF EXISTS dbo.vault_keys; 
DROP TABLE IF EXISTS dbo.api_tokens; 
DROP TABLE IF EXISTS dbo.applications; 
DROP TABLE IF EXISTS dbo.tenants; 


-- SELECT 'DROP SEQUENCE IF EXISTS ' + SEQUENCE_SCHEMA + '.' + SEQUENCE_NAME + '; ' FROM INFORMATION_SCHEMA.SEQUENCES 

DROP SEQUENCE IF EXISTS dbo.seq_tenants; 
DROP SEQUENCE IF EXISTS dbo.seq_applications; 
DROP SEQUENCE IF EXISTS dbo.seq_vault_keys; 
DROP SEQUENCE IF EXISTS dbo.seq_vault_secrets; 
DROP SEQUENCE IF EXISTS dbo.seq_api_tokens; 



-- SELECT 'DROP ' + ROUTINE_TYPE + ' IF EXISTS ' + SPECIFIC_SCHEMA + '.' + SPECIFIC_NAME + '; ' FROM INFORMATION_SCHEMA.ROUTINES 
	




/* =========================
   SEQUENCES (idempotent)
   ========================= */

IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = 'seq_tenants' AND schema_id = SCHEMA_ID('dbo'))
    CREATE SEQUENCE dbo.seq_tenants
        AS bigint
        START WITH 1
        INCREMENT BY 1;
GO

IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = 'seq_applications' AND schema_id = SCHEMA_ID('dbo'))
    CREATE SEQUENCE dbo.seq_applications
        AS bigint
        START WITH 1
        INCREMENT BY 1;
GO

IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = 'seq_vault_keys' AND schema_id = SCHEMA_ID('dbo'))
    CREATE SEQUENCE dbo.seq_vault_keys
        AS bigint
        START WITH 1
        INCREMENT BY 1;
GO

IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = 'seq_vault_secrets' AND schema_id = SCHEMA_ID('dbo'))
    CREATE SEQUENCE dbo.seq_vault_secrets
        AS bigint
        START WITH 1
        INCREMENT BY 1;
GO

IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = 'seq_api_tokens' AND schema_id = SCHEMA_ID('dbo'))
    CREATE SEQUENCE dbo.seq_api_tokens
        AS bigint
        START WITH 1
        INCREMENT BY 1;
GO


/* =========================
   TABLE: tenants
   ========================= */

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'tenants' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.tenants
    (
         tenant_id bigint NOT NULL
         CONSTRAINT df_tenants_tenant_id DEFAULT (NEXT VALUE FOR dbo.seq_tenants) 
        ,tenant_slug nvarchar(128) NOT NULL  
        ,display_name nvarchar(255) NULL 
        ,created_at datetime NOT NULL CONSTRAINT df_tenants_created_at DEFAULT CURRENT_TIMESTAMP 
        ,CONSTRAINT pk_tenants PRIMARY KEY (tenant_id)
        ,CONSTRAINT uq_tenants_tenant_slug UNIQUE (tenant_slug)
    );
END
GO


/* =========================
   TABLE: applications
   ========================= */

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'applications' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.applications
    (
         app_id bigint NOT NULL
         CONSTRAINT df_applications_app_id DEFAULT (NEXT VALUE FOR dbo.seq_applications) 

        ,tenant_id bigint NOT NULL 
        ,app_slug nvarchar(128) NOT NULL 
        ,display_name nvarchar(255) NULL 
        ,created_at datetime NOT NULL CONSTRAINT df_applications_created_at DEFAULT (CURRENT_TIMESTAMP)
         
        ,CONSTRAINT pk_applications PRIMARY KEY (app_id)
         
        ,CONSTRAINT fk_applications_tenants
            FOREIGN KEY (tenant_id)
            REFERENCES dbo.tenants(tenant_id)
            ON DELETE CASCADE

        ,CONSTRAINT uq_applications_tenant_app_slug UNIQUE (tenant_id, app_slug)
    );
END
GO


/* =========================
   TABLE: vault_keys
   ========================= */

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'vault_keys' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.vault_keys
    (
         "key_id" bigint NOT NULL CONSTRAINT df_vault_keys_key_id DEFAULT (NEXT VALUE FOR dbo.seq_vault_keys)

        ,key_app_id bigint NOT NULL

        ,"key_name" nvarchar(255) NOT NULL
        ,key_version nvarchar(255) NOT NULL
        ,key_type nvarchar(50) NOT NULL

        ,key_identifier nvarchar(MAX) NOT NULL

        ,key_n nvarchar(MAX) NULL
        ,key_e nvarchar(MAX) NULL
        ,key_d nvarchar(MAX) NULL
        ,key_p nvarchar(MAX) NULL
        ,key_q nvarchar(MAX) NULL
        ,key_dp nvarchar(MAX) NULL
        ,key_dq nvarchar(MAX) NULL
        ,key_qi nvarchar(MAX) NULL

        ,key_crv nvarchar(MAX) NULL
        ,key_x nvarchar(MAX) NULL
        ,key_y nvarchar(MAX) NULL

        ,key_size int NULL

        ,key_operations nvarchar(MAX) NULL
        ,key_attributes nvarchar(MAX) NULL
        ,key_tags nvarchar(MAX) NULL

        ,key_is_latest bit NOT NULL CONSTRAINT df_vault_keys_is_latest DEFAULT ((1))
        ,key_created_at datetime NOT NULL CONSTRAINT df_vault_keys_created_at DEFAULT (CURRENT_TIMESTAMP)
        ,key_updated_at datetime NOT NULL CONSTRAINT df_vault_keys_updated_at DEFAULT (CURRENT_TIMESTAMP)
        ,key_deleted_at datetime NULL
         
        ,CONSTRAINT pk_vault_keys PRIMARY KEY ("key_id")

        ,CONSTRAINT fk_vault_keys_applications
            FOREIGN KEY (key_app_id)
            REFERENCES dbo.applications(app_id)
            ON DELETE CASCADE

        ,CONSTRAINT uq_vault_keys_name_version
            UNIQUE (key_app_id, "key_name", key_version)
    );
END
GO


/* =========================
   TABLE: vault_secrets
   ========================= */

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'vault_secrets' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.vault_secrets
    (
         secret_id bigint NOT NULL
            CONSTRAINT df_vault_secrets_secret_id DEFAULT (NEXT VALUE FOR dbo.seq_vault_secrets)

        ,secret_app_id bigint NOT NULL 
        ,secret_name nvarchar(255) NOT NULL 
        ,secret_version nvarchar(255) NOT NULL 
         
        ,secret_identifier nvarchar(MAX) NOT NULL 
        ,secret_value nvarchar(MAX) NOT NULL 
        ,secret_content_type nvarchar(100) NULL 
        ,secret_attributes nvarchar(MAX) NULL 
        ,secret_tags nvarchar(MAX) NULL 
        ,secret_is_latest bit NOT NULL CONSTRAINT df_vault_secrets_is_latest DEFAULT 1 

        ,secret_created_at datetime NOT NULL CONSTRAINT df_vault_secrets_created_at DEFAULT (CURRENT_TIMESTAMP)
        ,secret_deleted_at datetime NULL

        ,CONSTRAINT pk_vault_secrets PRIMARY KEY (secret_id)

        ,CONSTRAINT fk_vault_secrets_applications
            FOREIGN KEY (secret_app_id)
            REFERENCES dbo.applications(app_id)
            ON DELETE CASCADE

        ,CONSTRAINT uq_vault_secrets_name_version
            UNIQUE (secret_app_id, secret_name, secret_version)
    );
END
GO


/* =========================
   TABLE: api_tokens
   ========================= */

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'api_tokens' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.api_tokens
    (
         token_id bigint NOT NULL CONSTRAINT df_api_tokens_token_id DEFAULT (NEXT VALUE FOR dbo.seq_api_tokens) 
        ,app_id bigint NOT NULL 
        ,token_hash nvarchar(128) NOT NULL 
        ,"label" nvarchar(100) NULL 
         
        ,expires_at datetime NULL 
        ,created_at datetime NOT NULL CONSTRAINT df_api_tokens_created_at DEFAULT (CURRENT_TIMESTAMP)

        ,CONSTRAINT pk_api_tokens PRIMARY KEY (token_id)

        ,CONSTRAINT fk_api_tokens_applications
            FOREIGN KEY (app_id)
            REFERENCES dbo.applications(app_id)
            ON DELETE CASCADE

        ,CONSTRAINT uq_api_tokens_token_hash UNIQUE (token_hash)
    );
END
GO




-- ── Seed: default tenant + app so the emulator works out of the box ─
INSERT INTO tenants  (tenant_slug, display_name) 
VALUES ('local', 'Local Dev Tenant');


INSERT INTO applications (tenant_id, app_slug, display_name)
SELECT tenant_id, 'default', 'Default Vault'
FROM tenants WHERE tenant_slug = 'local';


INSERT INTO api_tokens
(
     app_id 
    ,token_hash 
    ,"label" 
)
VALUES
(
    1,
    CONVERT
	(
		varchar(64)
		,HASHBYTES
		(
            'SHA2_256',
            'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyLCJleHAiOjE4OTAyMzkwMjIsImlzcyI6Imh0dHBzOi8vbG9jYWxob3N0OjUwMDEvIn0.bHLeGTRqjJrmIJbErE-1Azs724E5ibzvrIc-UQL6pws'
        )
		,2
    )
	,'dev'
);
