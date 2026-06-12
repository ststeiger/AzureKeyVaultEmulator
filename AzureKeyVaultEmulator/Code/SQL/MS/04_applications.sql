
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
