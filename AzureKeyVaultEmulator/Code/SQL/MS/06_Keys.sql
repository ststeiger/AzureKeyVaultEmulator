
CREATE OR ALTER FUNCTION keys.tvf_key_latest
(
     @__app_id bigint
    ,@__name nvarchar(255)
)
RETURNS TABLE
AS
RETURN
(
    SELECT * 
    FROM dbo.vault_keys
    WHERE key_app_id = @__app_id
    AND key_name = @__name
    AND key_is_latest = 1
    AND key_deleted_at IS NULL
);


GO


CREATE OR ALTER FUNCTION keys.tvf_key_version
(
     @__app_id bigint
    ,@__name nvarchar(255)
    ,@__version nvarchar(255)
)
RETURNS TABLE
AS
RETURN
(
    SELECT * 
    FROM dbo.vault_keys
    WHERE key_app_id = @__app_id
    AND key_name = @__name
    AND key_version = @__version
    AND key_deleted_at IS NULL
);
GO



CREATE OR ALTER FUNCTION keys.tvf_key_list
(
    @__app_id bigint
)
RETURNS TABLE
AS
RETURN
(
    SELECT
         "key_id" 
        ,"key_name" 
        ,key_version
        ,key_identifier
        ,key_type
        ,key_operations
        ,key_attributes
        ,key_tags
        ,key_created_at
    FROM dbo.vault_keys 
    WHERE key_app_id = @__app_id 
    AND key_is_latest = 1 
    AND key_deleted_at IS NULL 
);


GO


CREATE OR ALTER FUNCTION keys.tvf_key_versions
(
     @__app_id BIGINT
    ,@__key_name   NVARCHAR(255)
)
RETURNS TABLE
AS
RETURN
(
    SELECT
         "key_id" 
        ,"key_name" 
        ,key_version
        ,key_identifier
        ,key_type
        ,key_operations
        ,key_attributes
        ,key_tags
        ,key_created_at
    FROM dbo.vault_keys
    WHERE key_app_id = @__app_id 
    AND "key_name" = @__key_name 
    AND key_deleted_at IS NULL
);

GO


