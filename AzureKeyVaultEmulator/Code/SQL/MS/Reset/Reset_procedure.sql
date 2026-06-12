
-- EXECUTE dbo.reset_all_sequences; 
CREATE OR ALTER PROCEDURE dbo.reset_all_sequences 
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @sql nvarchar(MAX);

    SET @sql =
        N'DECLARE @v bigint;
          DECLARE @sql nvarchar(MAX);
        ' + CHAR(13) + CHAR(10);

    SELECT @sql +=
        N'
        SELECT @v = ISNULL(MAX(' + QUOTENAME(isc.COLUMN_NAME) + N'), 0) + 1
        FROM ' + QUOTENAME(isc.TABLE_SCHEMA) + N'.' + QUOTENAME(isc.TABLE_NAME) + N';

        SET @sql = N''ALTER SEQUENCE '
        + QUOTENAME(iss.SEQUENCE_SCHEMA) + N'.' + QUOTENAME(iss.SEQUENCE_NAME)
        + N' RESTART WITH '' + CAST(@v AS nvarchar(20));

        EXEC(@sql);
        '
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
    WHERE isc.TABLE_NAME IS NOT NULL;

    EXEC(@sql);
END;
GO