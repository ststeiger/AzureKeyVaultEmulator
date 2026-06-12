
CREATE OR REPLACE FUNCTION secrets.tvf_secret_latest
(
     __app_id bigint
    ,__name text
)
RETURNS SETOF vault_secrets
LANGUAGE sql
AS $$
    SELECT *
    FROM vault_secrets
    WHERE secret_app_id = __app_id
    AND secret_name = __name
    AND secret_is_latest = 'true' 
    AND secret_deleted_at IS NULL
$$;




CREATE OR REPLACE FUNCTION secrets.tvf_secret_version
(
     __app_id bigint 
    ,__name text 
    ,__version text 
)
RETURNS SETOF vault_secrets
LANGUAGE sql
AS $$
    SELECT * 
    FROM vault_secrets 
    WHERE secret_app_id = __app_id 
    AND secret_name = __name 
    AND secret_version = __version 
    AND secret_deleted_at IS NULL
$$;


CREATE OR REPLACE FUNCTION secrets.tvf_secret_list
(
    __app_id bigint
)
RETURNS TABLE
(
     secret_id bigint
    ,secret_name varchar(255)
    ,secret_version varchar(255)
    ,secret_identifier text
    ,secret_content_type varchar(100)
    ,secret_attributes jsonb
    ,secret_tags jsonb
    ,secret_created_at timestamptz
)
LANGUAGE sql
AS $$
    SELECT
         secret_id
        ,secret_name
        ,secret_version
        ,secret_identifier
        ,secret_content_type
        ,secret_attributes
        ,secret_tags
        ,secret_created_at
    FROM vault_secrets
    WHERE secret_app_id = __app_id 
    AND secret_is_latest = 'true' 
    AND secret_deleted_at IS NULL
$$;



CREATE OR REPLACE FUNCTION secrets.tvf_secret_history
(
     __app_id bigint
    ,__name text
)
RETURNS TABLE
(
     secret_id bigint
    ,secret_name text
    ,secret_version text
    ,secret_identifier text
    ,secret_content_type text
    ,secret_attributes text
    ,secret_tags text
    ,secret_created_at timestamp
)
LANGUAGE sql
AS $$
    SELECT
         secret_id
        ,secret_name
        ,secret_version
        ,secret_identifier
        ,secret_content_type
        ,secret_attributes
        ,secret_tags
        ,secret_created_at
    FROM vault_secrets 
    WHERE secret_app_id = __app_id 
      AND secret_name = __name 
      AND secret_deleted_at IS NULL;
$$;
