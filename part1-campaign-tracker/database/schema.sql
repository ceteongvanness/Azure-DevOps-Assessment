-- Equivalent of the EF Core InitialCreate migration, for Azure SQL / SQL Server.
-- Idempotent: safe to run more than once.

IF OBJECT_ID(N'dbo.Campaigns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Campaigns
    (
        Id        INT IDENTITY(1, 1) NOT NULL,
        Name      NVARCHAR(200)      NOT NULL,
        StartDate DATETIME2          NOT NULL,   -- UTC
        EndDate   DATETIME2          NOT NULL,   -- UTC
        CONSTRAINT PK_Campaigns PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_Campaigns_EndAfterStart CHECK (EndDate > StartDate)
    );
END;
GO

IF OBJECT_ID(N'dbo.Events', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Events
    (
        Id         INT IDENTITY(1, 1) NOT NULL,
        EventType  NVARCHAR(50)       NOT NULL,
        [Timestamp] DATETIME2         NOT NULL,  -- UTC
        CampaignId INT                NOT NULL,
        CONSTRAINT PK_Events PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Events_Campaigns_CampaignId
            FOREIGN KEY (CampaignId) REFERENCES dbo.Campaigns (Id) ON DELETE CASCADE
    );

    -- Serves GET /api/campaigns/{id}: seek on CampaignId, rows already ordered by Timestamp.
    CREATE NONCLUSTERED INDEX IX_Events_CampaignId_Timestamp
        ON dbo.Events (CampaignId, [Timestamp]);
END;
GO

-- Demo data (matches HasData in CampaignDbContext)
IF NOT EXISTS (SELECT 1 FROM dbo.Campaigns WHERE Id = 1)
BEGIN
    SET IDENTITY_INSERT dbo.Campaigns ON;
    INSERT INTO dbo.Campaigns (Id, Name, StartDate, EndDate)
    VALUES (1, N'Spring Launch 2026', '2026-03-01T00:00:00', '2026-03-31T23:59:59');
    SET IDENTITY_INSERT dbo.Campaigns OFF;

    SET IDENTITY_INSERT dbo.Events ON;
    INSERT INTO dbo.Events (Id, CampaignId, EventType, [Timestamp])
    VALUES (1, 1, N'Impression', '2026-03-02T09:00:00'),
           (2, 1, N'Click',      '2026-03-02T09:05:00'),
           (3, 1, N'Conversion', '2026-03-03T14:30:00');
    SET IDENTITY_INSERT dbo.Events OFF;
END;
GO
