DO
$$
DECLARE
    r RECORD;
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
		-- SELECT setval('public.my_sequence', 123); 
        EXECUTE format(
            'SELECT setval(%L, COALESCE((SELECT MAX(%I) FROM %I.%I), 1), true)',
            format('%I.%I', r.sequence_schema, r.sequence_name),
            r.column_name,
            r.table_schema,
            r.table_name
        );
    END LOOP;
END;
$$;
