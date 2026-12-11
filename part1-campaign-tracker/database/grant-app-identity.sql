-- Gives the App Service managed identities (production and staging slot) least-privilege
-- access to the database. Run by the deploy pipeline as the Entra admin group, after migrations.
-- Idempotent. Variables are passed by sqlcmd / Invoke-Sqlcmd:
--   $(AppName)  e.g. app-campaigntracker-dev-abc123
--   (the slot identity is named '<app>/slots/staging')

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'$(AppName)')
    CREATE USER [$(AppName)] FROM EXTERNAL PROVIDER;

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'$(AppName)/slots/staging')
    CREATE USER [$(AppName)/slots/staging] FROM EXTERNAL PROVIDER;

-- Read and write data only. No DDL, so even a compromised app cannot alter or drop tables.
ALTER ROLE db_datareader ADD MEMBER [$(AppName)];
ALTER ROLE db_datawriter ADD MEMBER [$(AppName)];
ALTER ROLE db_datareader ADD MEMBER [$(AppName)/slots/staging];
ALTER ROLE db_datawriter ADD MEMBER [$(AppName)/slots/staging];
