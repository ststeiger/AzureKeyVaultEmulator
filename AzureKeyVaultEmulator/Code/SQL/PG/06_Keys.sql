
CREATE OR REPLACE FUNCTION keys.tvf_key_latest
(
     __app_id bigint
    ,__name   text
)
RETURNS TABLE
(
     "key_id" bigint
    ,key_app_id bigint
    ,"key_name" varchar(255)
    ,key_version varchar(255)
    ,key_type varchar(50)
    ,key_identifier text
    ,key_n text
    ,key_e text
    ,key_d text
    ,key_p text
    ,key_q text
    ,key_dp text
    ,key_dq text
    ,key_qi text
    ,key_crv text
    ,key_x text
    ,key_y text
    ,key_size int
    ,key_operations jsonb
    ,key_attributes jsonb
    ,key_tags jsonb
    ,key_is_latest boolean
    ,key_created_at timestamptz
    ,key_updated_at timestamptz
    ,key_deleted_at timestamptz
)
LANGUAGE sql
AS $$
    SELECT *
    FROM vault_keys
    WHERE key_app_id = __app_id
    AND "key_name" = __name
    AND key_is_latest = 'true' 
    AND key_deleted_at IS NULL
$$;


GO


CREATE OR REPLACE FUNCTION keys.tvf_key_version
(
     __app_id bigint
    ,__name text
    ,__version text
)
RETURNS SETOF vault_keys
LANGUAGE sql
AS $$
    SELECT * 
    FROM vault_keys 
    WHERE key_app_id = __app_id 
    AND "key_name" = __name 
    AND key_version = __version 
    AND key_deleted_at IS NULL 
$$;


GO 


CREATE OR REPLACE FUNCTION keys.tvf_key_list
(
    __app_id bigint
)
RETURNS TABLE
(
     "key_id" bigint 
    ,"key_name" varchar(255) 
    ,key_version varchar(255) 
    ,key_identifier text 
    ,key_type varchar(50) 
    ,key_operations jsonb 
    ,key_attributes jsonb 
    ,key_tags jsonb 
    ,key_created_at timestamptz 
)
LANGUAGE sql
AS $$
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
    FROM vault_keys 
    WHERE key_app_id = __app_id 
    AND key_is_latest = 'true' 
    AND key_deleted_at IS NULL 
$$;

GO 


CREATE OR REPLACE FUNCTION keys.tvf_key_versions
(
     __app_id bigint
    ,__name text
)
RETURNS TABLE
(
     "key_id" bigint
    ,"key_name" varchar(255)
    ,key_version varchar(255)
    ,key_identifier text
    ,key_type varchar(50)
    ,key_operations jsonb
    ,key_attributes jsonb
    ,key_tags jsonb
    ,key_created_at timestamptz
)
LANGUAGE sql
AS $$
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
    FROM vault_keys
    WHERE key_app_id = __app_id
    AND "key_name" = __name
    AND key_deleted_at IS NULL
$$;


GO 

