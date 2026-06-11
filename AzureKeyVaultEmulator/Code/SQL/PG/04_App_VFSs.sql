
CREATE OR REPLACE FUNCTION "authentication".get_token_context(__token text)
RETURNS TABLE
(
    app_id       integer,
    app_slug     text,
    tenant_id    integer,
    tenant_slug  text
)
LANGUAGE sql
AS $$
    SELECT
        a.app_id,
        a.app_slug,
        ten.tenant_id,
        ten.tenant_slug
    FROM api_tokens AS tok
    JOIN applications AS a ON a.app_id = tok.app_id
    JOIN tenants AS ten ON ten.tenant_id = a.tenant_id
    WHERE tok.token_hash = encode
	(
        sha256(convert_to(__token, 'UTF8')),
        'hex'
    )
    AND 
	(
        tok.expires_at IS NULL
        OR tok.expires_at > CURRENT_TIMESTAMP
    );
$$;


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

GO

