
CREATE OR REPLACE PROCEDURE secrets.usp_secret_upsert_version
(
     __app_id bigint
    ,__name text
    ,__version text
    ,__secret_identifier text
    ,__value text
    ,__content_type text
    ,__attributes text DEFAULT NULL
    ,__tags text DEFAULT NULL
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- Demote existing latest
    UPDATE vault_secrets
       SET secret_is_latest = 'false' 
     WHERE secret_app_id = __app_id
       AND secret_name = __name
       AND secret_is_latest = 'true' 
       AND secret_deleted_at IS NULL;

    -- Insert new latest version
    INSERT INTO vault_secrets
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
         __app_id
        ,__name
        ,__version
        ,__secret_identifier
        ,__value
        ,__content_type
        ,__attributes::jsonb 
        ,__tags::jsonb 
        ,'true' 
    );
END;
$$;



CREATE OR REPLACE PROCEDURE secrets.usp_secret_delete 
( 
     __app_id bigint 
    ,__secret_name text 
) 
LANGUAGE sql 
AS $$
    UPDATE vault_secrets 
       SET secret_deleted_at = CURRENT_TIMESTAMP 
    WHERE secret_app_id = __app_id 
    AND secret_name = __secret_name 
    AND secret_deleted_at IS NULL; 
$$;


CREATE OR REPLACE PROCEDURE keys.usp_key_version_create
( 
     __app_id bigint 
    ,__name text 
    ,__version text 
    ,__key_type text 
    ,__key_identifier text 
    ,__key_size int 
    ,__n text DEFAULT NULL 
    ,__e text DEFAULT NULL 
    ,__d text DEFAULT NULL 
    ,__p text DEFAULT NULL 
    ,__q text DEFAULT NULL 
    ,__dp text DEFAULT NULL 
    ,__dq text DEFAULT NULL 
    ,__qi text DEFAULT NULL 
    ,__key_operations text DEFAULT NULL 
    ,__key_attributes text DEFAULT NULL 
    ,__key_tags text DEFAULT NULL 
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- 1. Demote existing latest
    UPDATE vault_keys
       SET key_is_latest = 'false' 
     WHERE key_app_id = __app_id
       AND key_name = __name
       AND key_is_latest = 'true' 
       AND key_deleted_at IS NULL;

    -- 2. Insert new latest version
    INSERT INTO vault_keys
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
         __app_id
        ,__name
        ,__version
        ,__key_type
        ,__key_identifier
        ,__n
        ,__e
        ,__d
        ,__p
        ,__q
        ,__dp
        ,__dq
        ,__qi
        ,__key_size
        ,__key_operations::jsonb
        ,__key_attributes::jsonb
        ,__key_tags::jsonb
        ,'true' 
    );
END;
$$;


CREATE OR REPLACE PROCEDURE keys.usp_key_delete 
( 
     __app_id bigint 
    ,__key_name text 
) 
LANGUAGE sql 
AS $$
    UPDATE vault_keys 
       SET key_deleted_at = CURRENT_TIMESTAMP 
    WHERE key_app_id = __app_id 
    AND "key_name" = __key_name 
    AND key_deleted_at IS NULL; 
$$;


