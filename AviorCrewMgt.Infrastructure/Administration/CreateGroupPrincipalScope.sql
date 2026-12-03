CREATE TABLE dbo.AviorCrewGroupPrincipalScope
(
    GroupId int NOT NULL PRIMARY KEY REFERENCES dbo.Groups(Id) ON DELETE CASCADE,
    PrincipalIds nvarchar(max) NOT NULL
);
