-- Additive migration. Run once on a verified catalog after review.
CREATE TABLE dbo.AviorCrewWriteAudit
(
    EventId uniqueidentifier NOT NULL PRIMARY KEY NONCLUSTERED,
    OperationId uniqueidentifier NOT NULL UNIQUE NONCLUSTERED,
    ActorId nvarchar(128) NOT NULL,
    CrewId int NOT NULL,
    Operation nvarchar(64) NOT NULL,
    OccurredUtc datetime2(7) NOT NULL,
    BeforeVersion binary(8) NOT NULL,
    AfterVersion binary(8) NOT NULL,
    ChangedFields nvarchar(512) NOT NULL,
    RequestFingerprint binary(32) NOT NULL
);
CREATE CLUSTERED INDEX IX_AviorCrewWriteAudit_CrewTime
    ON dbo.AviorCrewWriteAudit(CrewId, OccurredUtc, EventId);
