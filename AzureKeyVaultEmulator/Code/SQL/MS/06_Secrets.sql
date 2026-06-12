
CREATE OR ALTER FUNCTION secrets.tvf_secret_latest
(
     @__app_id bigint 
    ,@__name nvarchar(255) 
)
    RETURNS table 
AS
RETURN
(
    SELECT * 
    FROM dbo.vault_secrets 
    WHERE secret_app_id = @__app_id 
    AND secret_name = @__name 
    AND secret_is_latest = 1 
    AND secret_deleted_at IS NULL 
);


GO


CREATE OR ALTER FUNCTION secrets.tvf_secret_version
(
     @__app_id bigint 
    ,@__name nvarchar(255) 
    ,@__version nvarchar(255) 
)
    RETURNS table 
AS
RETURN
(
    SELECT *
    FROM dbo.vault_secrets 
    WHERE secret_app_id = @__app_id 
    AND secret_name = @__name 
    AND secret_version = @__version 
    AND secret_deleted_at IS NULL 
);


GO


CREATE OR ALTER FUNCTION secrets.tvf_secret_list
(
     @__app_id bigint 
)
    RETURNS table 
AS
RETURN
(
    SELECT
         secret_id
        ,secret_name
        ,secret_version
        ,secret_identifier
        ,secret_content_type
        ,secret_attributes
        ,secret_tags
        ,secret_created_at
    FROM dbo.vault_secrets 
    WHERE secret_app_id = @__app_id 
    AND secret_is_latest = 1 
    AND secret_deleted_at IS NULL 
); 

GO

CREATE OR ALTER FUNCTION secrets.tvf_secret_history
( 
     @__app_id bigint 
    ,@__name nvarchar(255) 
) 
RETURNS table 
AS
RETURN
(
    SELECT
         secret_id 
        ,secret_name 
        ,secret_version 
        ,secret_identifier 
        ,secret_content_type 
        ,secret_attributes 
        ,secret_tags 
        ,secret_created_at 
    FROM dbo.vault_secrets 
    WHERE secret_app_id = @__app_id 
    AND secret_name = @__name 
    AND secret_deleted_at IS NULL 
    -- ORDER BY secret_created_at DESC 
);
GO
