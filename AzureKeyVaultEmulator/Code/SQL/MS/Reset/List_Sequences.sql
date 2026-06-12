SELECT 
	 iss.SEQUENCE_SCHEMA 
	,iss.SEQUENCE_NAME 
	 
	,isc.TABLE_SCHEMA 
	,isc.TABLE_NAME 
	,isc.COLUMN_NAME 
FROM information_schema.sequences AS iss 

OUTER APPLY 
( 
	SELECT 
		 TABLE_SCHEMA
		,TABLE_NAME
		,COLUMN_NAME 
	FROM INFORMATION_SCHEMA.COLUMNS AS isc 
	WHERE isc.column_default IS NOT NULL 
	AND isc.column_default LIKE '%NEXT%VALUE%FOR%'
	AND isc.column_default LIKE CONCAT('%', iss.SEQUENCE_NAME, '%') 
) AS isc 
