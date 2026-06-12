
-- DROP PROCEDURE IF EXISTS secrets.usp_secret_delete;
-- DROP PROCEDURE IF EXISTS secrets.usp_secret_upsert_version;
-- DROP PROCEDURE IF EXISTS keys.usp_key_delete;
-- DROP PROCEDURE IF EXISTS keys.usp_key_version_create;

GO 


IF NOT EXISTS 
(
    SELECT 1 FROM INFORMATION_SCHEMA.ROUTINES AS isr 
    WHERE isr.SPECIFIC_NAME = 'usp_secret_upsert_version' 
    AND isr.SPECIFIC_SCHEMA = 'secrets' 
)
BEGIN
    EXECUTE('CREATE PROCEDURE secrets.usp_secret_upsert_version AS ;'); 
END


GO


ALTER PROCEDURE secrets.usp_secret_upsert_version
(
     @__app_id bigint
    ,@__name nvarchar(255)
    ,@__version nvarchar(255)
    ,@__secret_identifier nvarchar(400)

    ,@__value nvarchar(MAX)
    ,@__content_type nvarchar(100)
    ,@__attributes nvarchar(MAX) = NULL
    ,@__tags nvarchar(MAX) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRAN;

        -- Demote existing latest 
        UPDATE dbo.vault_secrets WITH (UPDLOCK, HOLDLOCK) 
			SET secret_is_latest = 0 
        WHERE secret_app_id = @__app_id 
        AND secret_name = @__name 
        AND secret_is_latest = 1 
        AND secret_deleted_at IS NULL 
		;

        -- Insert new latest version
        INSERT INTO dbo.vault_secrets 
        (
             secret_app_id
            ,secret_name
            ,secret_version
            ,secret_identifier
            ,secret_value
            ,secret_content_type
            ,secret_attributes
            ,secret_tags
            ,secret_is_latest
        )
        VALUES
        (
             @__app_id
            ,@__name
            ,@__version
            ,@__secret_identifier
            ,@__value
            ,@__content_type
            ,@__attributes
            ,@__tags
            ,1
        );

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK;

        THROW;
    END CATCH
END;


GO


IF NOT EXISTS 
(
    SELECT 1 FROM INFORMATION_SCHEMA.ROUTINES AS isr 
    WHERE isr.SPECIFIC_NAME = 'usp_secret_delete' 
    AND isr.SPECIFIC_SCHEMA = 'secrets' 
)
BEGIN
    EXECUTE('CREATE PROCEDURE secrets.usp_secret_delete AS ;'); 
END


GO


ALTER PROCEDURE secrets.usp_secret_delete
(
     @__app_id bigint 
    ,@__secret_name nvarchar(255) 
)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.vault_secrets 
       SET secret_deleted_at = CURRENT_TIMESTAMP 
    WHERE secret_app_id = @__app_id 
    AND secret_name = @__secret_name 
    AND secret_deleted_at IS NULL; 
END


GO


IF NOT EXISTS 
(
    SELECT 1 FROM INFORMATION_SCHEMA.ROUTINES AS isr 
    WHERE isr.SPECIFIC_NAME = 'usp_key_version_create' 
    AND isr.SPECIFIC_SCHEMA = 'keys' 
)
BEGIN
    EXECUTE('CREATE PROCEDURE keys.usp_key_version_create AS ;'); 
END


GO


ALTER PROCEDURE keys.usp_key_version_create
(
     @__app_id bigint 
    ,@__name nvarchar(255)
    ,@__version nvarchar(255)
    ,@__key_type nvarchar(50)
    ,@__key_identifier nvarchar(255)
    ,@__key_size int 

    ,@__n nvarchar(MAX) = NULL
    ,@__e nvarchar(MAX) = NULL
    ,@__d nvarchar(MAX) = NULL
    ,@__p nvarchar(MAX) = NULL
    ,@__q nvarchar(MAX) = NULL
    ,@__dp nvarchar(MAX) = NULL
    ,@__dq nvarchar(MAX) = NULL
    ,@__qi nvarchar(MAX) = NULL
     
    ,@__key_operations nvarchar(MAX) = NULL
    ,@__key_attributes nvarchar(MAX) = NULL
    ,@__key_tags nvarchar(MAX) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRAN;

        -- 1. Demote existing latest
        UPDATE dbo.vault_keys 
			SET key_is_latest = 0 
        WHERE key_app_id = @__app_id 
		AND "key_name" = @__name 
		AND key_is_latest = 1 
		AND key_deleted_at IS NULL;

        -- 2. Insert new latest version
        INSERT INTO dbo.vault_keys
        (
             key_app_id
            ,"key_name"
            ,key_version
            ,key_type
            ,key_identifier
            ,key_n
            ,key_e
            ,key_d
            ,key_p
            ,key_q
            ,key_dp
            ,key_dq
            ,key_qi
            ,key_size
            ,key_operations
            ,key_attributes
            ,key_tags
            ,key_is_latest
        )
        VALUES
        (
             @__app_id
            ,@__name
            ,@__version
            ,@__key_type
            ,@__key_identifier
            ,@__n
            ,@__e
            ,@__d
            ,@__p
            ,@__q
            ,@__dp
            ,@__dq
            ,@__qi
            ,@__key_size
            ,@__key_operations
            ,@__key_attributes
            ,@__key_tags
            ,1
        );

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 
            ROLLBACK;

        THROW;
    END CATCH
END;


GO


IF NOT EXISTS 
(
    SELECT 1 FROM INFORMATION_SCHEMA.ROUTINES AS isr 
    WHERE isr.SPECIFIC_NAME = 'usp_key_delete' 
    AND isr.SPECIFIC_SCHEMA = 'keys' 
)
BEGIN
    EXECUTE('CREATE PROCEDURE keys.usp_key_delete AS;');
END


GO


ALTER PROCEDURE keys.usp_key_delete
     @__app_id bigint
    ,@__key_name nvarchar(255)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.vault_keys 
       SET key_deleted_at = CURRENT_TIMESTAMP 
    WHERE key_app_id = @__app_id 
    AND "key_name" = @__key_name 
    AND key_deleted_at IS NULL; 
END


GO

