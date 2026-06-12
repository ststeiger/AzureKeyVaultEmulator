
CREATE OR REPLACE FUNCTION applications.tvf_resolve_app_id
(
     __tenant_slug text
    ,__app_slug    text
)
RETURNS TABLE
(
    app_id bigint
)
LANGUAGE sql
AS $$
    SELECT a.app_id
    FROM applications AS a
    JOIN tenants AS t ON t.tenant_id = a.tenant_id
    WHERE t.tenant_slug = __tenant_slug
    AND a.app_slug = __app_slug
$$;
