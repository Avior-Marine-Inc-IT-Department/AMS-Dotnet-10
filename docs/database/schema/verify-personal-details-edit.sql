-- .100 test catalog only. Read-only metadata and anonymous aggregate counts.
-- Run verify-crew-profile.sql separately for the EF6 migration comparison.
SELECT SERVERPROPERTY('ProductVersion'), compatibility_level, GETUTCDATE() AS checked_utc,
 HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','VIEW DEFINITION') AS metadata_access
FROM sys.databases WHERE database_id=DB_ID();

SELECT 'Column', t.name, c.name, TYPE_NAME(c.user_type_id), c.max_length AS bytes,
 c.is_nullable, c.is_identity, c.is_computed, d.definition AS default_expression
FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id
LEFT JOIN sys.default_constraints d ON d.object_id=c.default_object_id
WHERE t.schema_id=SCHEMA_ID('dbo') AND t.name IN ('People','PhotoFiles','CrewRemarks','NREs','Audits')
ORDER BY t.name,c.column_id;

SELECT 'Reference',OBJECT_NAME(f.parent_object_id),COL_NAME(f.parent_object_id,k.parent_column_id),
 OBJECT_NAME(f.referenced_object_id),COL_NAME(f.referenced_object_id,k.referenced_column_id),
 f.delete_referential_action_desc,f.is_disabled,f.is_not_trusted
FROM sys.foreign_keys f JOIN sys.foreign_key_columns k ON f.object_id=k.constraint_object_id
WHERE f.referenced_object_id=OBJECT_ID('dbo.People')
 OR f.parent_object_id IN (OBJECT_ID('dbo.People'),OBJECT_ID('dbo.CrewRemarks'),OBJECT_ID('dbo.NREs'),
 OBJECT_ID('dbo.PhotoFiles'),OBJECT_ID('dbo.Audits'))
ORDER BY 2,3;

SELECT 'Index',t.name,c.name,i.is_unique,i.is_primary_key,i.is_disabled,k.key_ordinal
FROM sys.tables t JOIN sys.indexes i ON i.object_id=t.object_id
JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id
JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=k.column_id
WHERE t.schema_id=SCHEMA_ID('dbo') AND t.name IN ('People','PhotoFiles','CrewRemarks','NREs','Audits')
ORDER BY t.name,i.index_id,k.key_ordinal;
SELECT 'Objects',t.name,
 (SELECT COUNT(*) FROM sys.triggers WHERE parent_id=t.object_id) AS triggers,
 (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id=t.object_id) AS checks,
 (SELECT COUNT(*) FROM sys.columns WHERE object_id=t.object_id AND system_type_id=189) AS versions
FROM sys.tables t WHERE t.schema_id=SCHEMA_ID('dbo')
 AND t.name IN ('People','PhotoFiles','CrewRemarks','NREs','Audits','CrewAssignments','CrewContracts');

SELECT 'People',COUNT(*) AS total,COUNT(*)-COUNT(Bday) AS no_birth,
 COUNT(CASE WHEN Bday>GETDATE() THEN 1 END) AS future_birth,
 COUNT(CASE WHEN Bday<=GETDATE() AND (Age IS NULL OR Age<>DATEDIFF(year,Bday,GETDATE())-
 CASE WHEN DATEADD(year,DATEDIFF(year,Bday,GETDATE()),Bday)>GETDATE() THEN 1 ELSE 0 END) THEN 1 END) AS stale_age,
 COUNT(*)-COUNT(NULLIF(LTRIM(EmailAddress),'')) AS no_email,
 COUNT(*)-COUNT(NULLIF(LTRIM(ContactNumber),'')) AS no_contact,
 COUNT(*)-COUNT(NULLIF(LTRIM(MiddleName),'')) AS blank_middle,
 COUNT(*)-COUNT(NULLIF(LTRIM(BPlace),'')) AS no_birthplace,
 COUNT(*)-COUNT(Address) AS null_address,COUNT(*)-COUNT(City) AS null_city,
 COUNT(CASE WHEN EmailVerified=1 THEN 1 END) AS verified,
 COUNT(CASE WHEN RegistrationApproved=1 THEN 1 END) AS approved
FROM dbo.People;

SELECT 'Identifiers',COUNT(NULLIF(LTRIM(SRNnumber),'')) AS srn_present,
 COUNT(CASE WHEN NULLIF(LTRIM(SRNnumber),'') IS NOT NULL AND
 (LEN(SRNnumber)<>10 OR SRNnumber LIKE '%[^0-9]%') THEN 1 END) AS malformed_srn,
 COUNT(CASE WHEN SRNnumber LIKE '0%' THEN 1 END) AS leading_zero,
 COUNT(CASE WHEN FleetID=3 AND NULLIF(LTRIM(SeaCrewNumber),'') IS NULL THEN 1 END) AS fleet3_missing_sea,
 COUNT(CASE WHEN EmploymentStatus='INACTIVE' AND Inactive=0 THEN 1 END) AS inactive_flag_off,
 COUNT(CASE WHEN EmploymentStatus='ACTIVE' AND Inactive=1 THEN 1 END) AS active_flag_on,
 COUNT(CASE WHEN Remarks='NRE' AND EmploymentStatus='ACTIVE' THEN 1 END) AS active_nre,
 COUNT(CASE WHEN Selected=1 AND Planned=0 THEN 1 END) AS selected_only,
 COUNT(CASE WHEN Planned=1 AND Selected=0 THEN 1 END) AS planned_only
FROM dbo.People;

SELECT 'Duplicate groups',
 (SELECT COUNT(*) FROM (SELECT 1 AS n FROM dbo.People GROUP BY LastName,FirstName,MiddleName HAVING COUNT(*)>1) g) AS names,
 (SELECT COUNT(*) FROM (SELECT 1 AS n FROM dbo.People WHERE NULLIF(LTRIM(SRNnumber),'') IS NOT NULL GROUP BY SRNnumber HAVING COUNT(*)>1) g) AS srn,
 (SELECT COUNT(*) FROM (SELECT 1 AS n FROM dbo.People WHERE NULLIF(LTRIM(CrewNumber),'') IS NOT NULL GROUP BY CrewNumber HAVING COUNT(*)>1) g) AS ams,
 (SELECT COUNT(*) FROM (SELECT 1 AS n FROM dbo.People WHERE NULLIF(LTRIM(EmailAddress),'') IS NOT NULL GROUP BY EmailAddress HAVING COUNT(*)>1) g) AS emails;

WITH single_contract AS (
 SELECT CrewID,MAX(CrewContractID) AS id FROM dbo.CrewContracts GROUP BY CrewID HAVING COUNT(*)=1
)
SELECT 'Cascade candidates',COUNT(*) AS eligible,
 COUNT(CASE WHEN c.Status='FINISHED CONTRACT' THEN 1 END) AS finished,
 COUNT(CASE WHEN c.Status='NO CONTRACT' THEN 1 END) AS placeholders,
 COUNT(CASE WHEN a.CrewID IS NULL OR a.CrewID<>p.ID THEN 1 END) AS uncertain_assignment,
 COUNT(CASE WHEN EXISTS_FLAG.id IS NULL THEN 1 END) AS no_crew_assignment
FROM dbo.People p JOIN single_contract s ON s.CrewID=p.ID JOIN dbo.CrewContracts c ON c.CrewContractID=s.id
LEFT JOIN dbo.CrewAssignments a ON a.CrewAssignmentID=c.CrewAssignmentID
OUTER APPLY (SELECT TOP(1) CrewAssignmentID id FROM dbo.CrewAssignments WHERE CrewID=p.ID) EXISTS_FLAG
WHERE ISNULL(p.AviorStatus,'') NOT IN ('ASSIGNED','ON-BOARD');

SELECT 'Related',
 (SELECT COUNT(*) FROM dbo.People p WHERE NOT EXISTS(SELECT 1 FROM dbo.CrewAssignments a WHERE a.CrewID=p.ID)) AS no_assignment,
 (SELECT COUNT(*) FROM dbo.PhotoFiles WHERE FileType=1) AS pictures,
 (SELECT COUNT(*) FROM dbo.PhotoFiles WHERE FileType=1 AND ISNULL(DATALENGTH(Content),0)=0) AS empty_pictures,
 (SELECT COUNT(*) FROM (SELECT PersonID FROM dbo.PhotoFiles WHERE FileType=1 GROUP BY PersonID HAVING COUNT(*)>1) x) AS multiple_pictures,
 (SELECT COUNT(*) FROM dbo.CrewRemarks) AS remarks,
 (SELECT COUNT(*) FROM dbo.NREs) AS nre_rows,
 (SELECT COUNT(*) FROM dbo.Audits WHERE URLAccessed LIKE '%/Crew/CrewEditViewPartial/%') AS audit_paths;

SELECT 'Dependency checks',
 (SELECT COUNT(*) FROM dbo.NREs n LEFT JOIN dbo.People p ON p.ID=n.CrewID WHERE p.ID IS NULL) AS unresolved_nre,
 (SELECT COUNT(*) FROM dbo.CrewRemarks r LEFT JOIN dbo.DocTypes d ON d.DocTypeID=r.DocTypeID
  WHERE r.DocTypeID IS NOT NULL AND d.DocTypeID IS NULL) AS unresolved_license,
 (SELECT COUNT(*) FROM dbo.Fleets WHERE FleetID=3 AND FleetCode='FLEETC') AS fleet3_is_c,
 (SELECT COUNT(*) FROM dbo.People WHERE EmploymentStatus='INACTIVE') AS inactive_status,
 (SELECT COUNT(*) FROM dbo.People WHERE Inactive=1) AS inactive_bit;

SELECT 'SQL dependency',o.type_desc,OBJECT_NAME(d.referenced_id),COUNT(DISTINCT d.referencing_id)
FROM sys.sql_expression_dependencies d JOIN sys.objects o ON d.referencing_id=o.object_id
WHERE d.referenced_id IN (OBJECT_ID('dbo.People'),OBJECT_ID('dbo.CrewRemarks'),
 OBJECT_ID('dbo.NREs'),OBJECT_ID('dbo.PhotoFiles'),OBJECT_ID('dbo.Audits'))
GROUP BY o.type_desc,d.referenced_id;

-- Split missing links from conflicting owners before assessing the legacy rank/fleet copy.
WITH one_contract AS (
 SELECT CrewID, MAX(CrewContractID) AS id FROM dbo.CrewContracts GROUP BY CrewID HAVING COUNT(*)=1
)
SELECT 'Link detail', COUNT(CASE WHEN a.CrewAssignmentID IS NULL THEN 1 END) AS absent,
 COUNT(CASE WHEN a.CrewAssignmentID IS NOT NULL AND a.CrewID IS NULL THEN 1 END) AS ownerless,
 COUNT(CASE WHEN a.CrewID<>p.ID THEN 1 END) AS wrong_owner,
 COUNT(CASE WHEN a.CrewID=p.ID AND
 (ISNULL(c.FleetID,-1)<>ISNULL(p.FleetID,-1) OR ISNULL(c.RankID,-1)<>ISNULL(p.RankID,-1)
 OR ISNULL(a.FleetID,-1)<>ISNULL(p.FleetID,-1) OR ISNULL(a.RankID,-1)<>ISNULL(p.RankID,-1))
 THEN 1 END) AS would_change_placement
FROM one_contract s JOIN dbo.People p ON p.ID=s.CrewID JOIN dbo.CrewContracts c ON c.CrewContractID=s.id
LEFT JOIN dbo.CrewAssignments a ON a.CrewAssignmentID=c.CrewAssignmentID
WHERE ISNULL(p.AviorStatus,'') NOT IN ('ASSIGNED','ON-BOARD');

-- Distinct legacy consumers. Counts represent initial predicates, not final payroll eligibility.
SELECT 'Inactive consumers',
 COUNT(CASE WHEN AviorStatus='ON-BOARD' AND Inactive=0 THEN 1 END) AS onboard_unflagged,
 COUNT(CASE WHEN AviorStatus='ON-BOARD' AND Inactive=1 THEN 1 END) AS onboard_flagged,
 COUNT(CASE WHEN EmploymentStatus='ACTIVE' AND AviorStatus='ON-BOARD' AND Inactive=1 THEN 1 END) AS active_onboard_flagged,
 COUNT(CASE WHEN EmploymentStatus='INACTIVE' AND FleetID IS NOT NULL AND Inactive=0 THEN 1 END) AS fleet_alert_candidates
FROM dbo.People;
