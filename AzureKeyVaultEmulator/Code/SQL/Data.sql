
-- ── Seed: default tenant + app so the emulator works out of the box ─
INSERT INTO tenants  (tenant_slug, display_name) 
VALUES ('local', 'Local Dev Tenant');


INSERT INTO applications (tenant_id, app_slug, display_name)
SELECT tenant_id, 'default', 'Default Vault'
FROM tenants WHERE tenant_slug = 'local';


-- MS-SQL: 
EXEC authentication.insert_api_token
      @__app_id = 1
    , @__token = 'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyLCJleHAiOjE4OTAyMzkwMjIsImlzcyI6Imh0dHBzOi8vbG9jYWxob3N0OjUwMDEvIn0.bHLeGTRqjJrmIJbErE-1Azs724E5ibzvrIc-UQL6pws'
    , @__label = 'dev'
;

-- PostgreSQL: 
CALL authentication.insert_api_token
(
       1
      ,'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyLCJleHAiOjE4OTAyMzkwMjIsImlzcyI6Imh0dHBzOi8vbG9jYWxob3N0OjUwMDEvIn0.bHLeGTRqjJrmIJbErE-1Azs724E5ibzvrIc-UQL6pws'
      ,'dev'
);
