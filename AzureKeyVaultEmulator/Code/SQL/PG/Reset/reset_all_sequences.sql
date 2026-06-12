
-- CALL public.reset_all_sequences()
CREATE OR REPLACE PROCEDURE reset_all_sequences()
LANGUAGE plpgsql
AS
$$
DECLARE
    r RECORD;
    v_max bigint;
BEGIN
    FOR r IN
        SELECT
             iss.sequence_schema
            ,iss.sequence_name
            ,isc.table_schema
            ,isc.table_name
            ,isc.column_name
        FROM information_schema.sequences AS iss
        JOIN LATERAL
        (
            SELECT
                 table_schema
                ,table_name
                ,column_name
            FROM information_schema.columns AS isc
            WHERE isc.column_default LIKE '%nextval%'
              AND isc.column_default LIKE CONCAT('%', iss.sequence_name, '%')
        ) AS isc
        ON TRUE
    LOOP
        -- compute max value from the referenced table column
        EXECUTE format(
            'SELECT COALESCE(MAX(%I), 0) + 1 FROM %I.%I',
            r.column_name,
            r.table_schema,
            r.table_name
        )
        INTO v_max;

        -- reset sequence
        EXECUTE format(
            'SELECT setval(%L, %s, true)',
            format('%I.%I', r.sequence_schema, r.sequence_name),
            v_max
        );
    END LOOP;
END;
$$;