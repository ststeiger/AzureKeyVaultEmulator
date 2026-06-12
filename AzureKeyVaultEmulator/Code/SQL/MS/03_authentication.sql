
CREATE OR ALTER PROCEDURE "authentication".insert_api_token 
( 
      @__app_id int 
    , @__token varchar(MAX) 
    , @__label nvarchar(100) 
) 
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.api_tokens
    (
		 app_id 
		,token_hash 
		,"label" 
    )
    VALUES
    (
         @__app_id
        ,CONVERT
        (
               varchar(64)
              ,HASHBYTES
                (
                     'SHA2_256'
                    ,@__token
                )
              , 2
        ) 
       ,@__label
    );
END;


GO


CREATE OR ALTER FUNCTION "authentication".get_token_context 
(
    @__token varchar(MAX)
)
RETURNS TABLE
AS
RETURN
(
    SELECT
        a.app_id,
        a.app_slug,
        ten.tenant_id,
        ten.tenant_slug
    FROM api_tokens AS tok
    INNER JOIN applications AS a ON a.app_id = tok.app_id
    INNER JOIN tenants AS ten ON ten.tenant_id = a.tenant_id
    WHERE tok.token_hash = CONVERT
    (
         varchar(64)
		,HASHBYTES('SHA2_256', @__token)
		,2
    )
    AND
    (
        tok.expires_at IS NULL 
        OR 
		tok.expires_at > CURRENT_TIMESTAMP 
    )
);
GO
