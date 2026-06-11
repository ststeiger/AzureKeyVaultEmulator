
CREATE OR ALTER FUNCTION "authentication".get_token_context 
(
    @__token varchar(MAX)
)
RETURNS TABLE
AS
RETURN
(
    SELECT
        a.app_id,
        a.app_slug,
        ten.tenant_id,
        ten.tenant_slug
    FROM api_tokens AS tok
    INNER JOIN applications AS a ON a.app_id = tok.app_id
    INNER JOIN tenants AS ten ON ten.tenant_id = a.tenant_id
    WHERE tok.token_hash = CONVERT
    (
         varchar(64)
		,HASHBYTES('SHA2_256', @__token)
		,2
    )
    AND
    (
        tok.expires_at IS NULL 
        OR 
		tok.expires_at > CURRENT_TIMESTAMP 
    )
);
GO

CREATE OR ALTER FUNCTION applications.tvf_resolve_app_id
(
     @__tenant_slug nvarchar(128)
    ,@__app_slug nvarchar(128)
)
RETURNS TABLE
AS
RETURN
(
    SELECT a.app_id 
    FROM dbo.applications AS a 
    JOIN dbo.tenants AS t ON t.tenant_id = a.tenant_id 
    WHERE t.tenant_slug = @__tenant_slug
    AND a.app_slug = @__app_slug
);
GO
