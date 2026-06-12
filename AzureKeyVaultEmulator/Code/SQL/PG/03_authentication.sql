
CREATE OR REPLACE PROCEDURE "authentication".insert_api_token
(
      IN __app_id integer
    , IN __token text
    , IN __label varchar(100)
)
LANGUAGE plpgsql
AS
$$
BEGIN
    INSERT INTO api_tokens
    (
         app_id 
        ,token_hash 
        ,"label" 
    )
    SELECT 
         __app_id AS app_id 
		 -- CREATE EXTENSION IF NOT EXISTS pgcrypto; 
		 --,encode( digest(__token, 'sha256'), 'hex' ) AS token_hash 
		 ,encode(sha256(__token::bytea), 'hex') 
        ,__label AS "label"  
    ;
END;
$$;



CREATE OR REPLACE FUNCTION "authentication".get_token_context(__token text)
RETURNS TABLE
(
    app_id       bigint,
    app_slug     text,
    tenant_id    bigint,
    tenant_slug  text
)
LANGUAGE sql
AS $$
    SELECT
         a.app_id
        ,a.app_slug
        ,ten.tenant_id
        ,ten.tenant_slug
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
