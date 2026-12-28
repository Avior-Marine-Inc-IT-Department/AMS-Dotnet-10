-- SQL Server 2014, .100 test database only. SELECT statements only.
-- Requires VIEW DEFINITION and read access. No individual crew or file data returned.
SELECT SERVERPROPERTY('ProductVersion') AS version, compatibility_level,
       HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','VIEW DEFINITION') AS can_read_metadata
FROM sys.databases WHERE database_id = DB_ID();

SELECT t.name, c.name, ty.name, c.max_length AS bytes, c.precision, c.scale, c.is_nullable, c.is_identity
FROM sys.tables t JOIN sys.columns c ON t.object_id=c.object_id
JOIN sys.types ty ON c.user_type_id=ty.user_type_id
WHERE t.schema_id=SCHEMA_ID('dbo') AND t.name IN ('CrewAssignments','CrewContracts','ContractFiles','CrewReplacements','CrewChanges','AviorHists','Allotments','TempAllotments','PnIModels','BasicWages','SalaryTypes','CrewSeaServices','CrewBackgrounds','CrewPayrolls','VesselCBAs','Allowances','Bonus','Extras','Seniorities','PrincipalBonusSteps','RejoiningBonusSteps','PortsLists')
ORDER BY t.name,c.column_id;

SELECT 'FK', OBJECT_NAME(f.parent_object_id) AS source_table, COL_NAME(f.parent_object_id,k.parent_column_id) AS source_column,
       OBJECT_NAME(f.referenced_object_id) AS target_table, COL_NAME(f.referenced_object_id,k.referenced_column_id) AS target_column,
       f.delete_referential_action_desc, f.is_disabled, f.is_not_trusted
FROM sys.foreign_keys f JOIN sys.foreign_key_columns k ON f.object_id=k.constraint_object_id
WHERE f.parent_object_id IN (SELECT object_id FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name IN ('CrewAssignments','CrewContracts','ContractFiles','CrewReplacements','CrewChanges','AviorHists','Allotments','TempAllotments','PnIModels','BasicWages','SalaryTypes','CrewSeaServices','CrewBackgrounds','CrewPayrolls','VesselCBAs','Allowances','Bonus','Extras','Seniorities','PrincipalBonusSteps','RejoiningBonusSteps','PortsLists'))
   OR f.referenced_object_id IN (SELECT object_id FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name IN ('CrewAssignments','CrewContracts','ContractFiles','CrewReplacements','CrewChanges','AviorHists','Allotments','TempAllotments','PnIModels','BasicWages','SalaryTypes','CrewSeaServices','CrewBackgrounds','CrewPayrolls','VesselCBAs','Allowances','Bonus','Extras','Seniorities','PrincipalBonusSteps','RejoiningBonusSteps','PortsLists'));

SELECT 'Index', t.name, c.name, i.is_primary_key, i.is_unique, i.is_disabled, k.key_ordinal, i.index_id
FROM sys.tables t JOIN sys.indexes i ON t.object_id=i.object_id
JOIN sys.index_columns k ON i.object_id=k.object_id AND i.index_id=k.index_id
JOIN sys.columns c ON k.object_id=c.object_id AND k.column_id=c.column_id
WHERE t.schema_id=SCHEMA_ID('dbo') AND t.name IN ('CrewAssignments','CrewContracts','ContractFiles','CrewReplacements','CrewChanges','AviorHists','Allotments','TempAllotments','PnIModels','BasicWages','SalaryTypes','CrewSeaServices','CrewBackgrounds','CrewPayrolls','VesselCBAs','Allowances','Bonus','Extras','Seniorities','PrincipalBonusSteps','RejoiningBonusSteps','PortsLists')
ORDER BY t.name,i.index_id,k.key_ordinal;

SELECT 'Triggers', COUNT(*) AS triggers FROM sys.triggers
WHERE parent_id IN (SELECT object_id FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name IN ('CrewAssignments','CrewContracts','ContractFiles','CrewReplacements','CrewChanges','AviorHists','Allotments','TempAllotments','PnIModels','BasicWages','SalaryTypes','CrewSeaServices','CrewBackgrounds','CrewPayrolls','VesselCBAs','Allowances','Bonus','Extras','Seniorities','PrincipalBonusSteps','RejoiningBonusSteps','PortsLists'));

SELECT 'Contracts', COUNT(*) AS contracts, COUNT(*)-COUNT(c.CrewID) AS missing_owner,
       COUNT(*)-COUNT(c.CrewAssignmentID) AS unlinked,
       COUNT(CASE WHEN c.CrewID<>a.CrewID THEN 1 END) AS different_owner,
       COUNT(CASE WHEN c.CrewID=a.CrewID THEN 1 END) AS matching_owner,
       COUNT(CASE WHEN c.ContractNo=0 THEN 1 END) AS number_zero,
       COUNT(CASE WHEN c.ContractDuration<=0 THEN 1 END) AS nonpositive_months,
       COUNT(CASE WHEN c.StartofContract>c.EndofContract THEN 1 END) AS reversed_dates
FROM dbo.CrewContracts c LEFT JOIN dbo.CrewAssignments a ON a.CrewAssignmentID=c.CrewAssignmentID;

SELECT 'Matched', COUNT(*) AS pairs,
       COUNT(CASE WHEN c.PrincipalID<>a.PrincipalID THEN 1 END) AS principal_conflict,
       COUNT(CASE WHEN c.VesselID<>a.VesselID THEN 1 END) AS vessel_conflict,
       COUNT(CASE WHEN c.FleetID<>a.FleetID THEN 1 END) AS fleet_conflict,
       COUNT(CASE WHEN c.RankID<>a.RankID THEN 1 END) AS rank_conflict,
       COUNT(CASE WHEN c.StartofContract<>a.SignOnDate THEN 1 END) AS start_conflict,
       COUNT(CASE WHEN c.EndofContract<>a.SignOffDate THEN 1 END) AS end_conflict
FROM dbo.CrewContracts c JOIN dbo.CrewAssignments a ON a.CrewAssignmentID=c.CrewAssignmentID AND a.CrewID=c.CrewID;

WITH uploaded AS (
    SELECT CrewContractID, COUNT(*) AS n, COUNT(CASE WHEN DATALENGTH(Content)>0 THEN 1 END) AS populated
    FROM dbo.ContractFiles GROUP BY CrewContractID
)
SELECT 'Coverage', COUNT(*)-COUNT(u.n) AS no_file_row, COUNT(CASE WHEN u.n>1 THEN 1 END) AS multiple_files,
       COUNT(CASE WHEN u.populated>0 AND c.DateSigned IS NULL THEN 1 END) AS upload_not_dated,
       COUNT(CASE WHEN ISNULL(u.populated,0)=0 AND c.DateSigned IS NOT NULL THEN 1 END) AS dated_without_upload
FROM dbo.CrewContracts c LEFT JOIN uploaded u ON u.CrewContractID=c.CrewContractID;

SELECT 'Files',FileType, COUNT(*) AS files, COUNT(CASE WHEN ContentType='application/pdf' THEN 1 END) AS declared_pdf,
       COUNT(CASE WHEN ISNULL(DATALENGTH(Content),0)=0 THEN 1 END) AS empty_files
FROM dbo.ContractFiles GROUP BY FileType;

WITH linked AS (
    SELECT c.CrewID,c.CrewAssignmentID,COUNT(DISTINCT c.CrewContractID) AS n,
           COUNT(CASE WHEN DATALENGTH(f.Content)>0 THEN 1 END) AS populated
    FROM dbo.CrewContracts c LEFT JOIN dbo.ContractFiles f ON f.CrewContractID=c.CrewContractID
    GROUP BY c.CrewID,c.CrewAssignmentID
)
SELECT 'Assignments',COUNT(*) AS assignments,COUNT(*)-COUNT(a.CrewID) AS missing_owner,
       COUNT(*)-COUNT(l.n) AS no_same_owner_contract, COUNT(CASE WHEN l.n>1 THEN 1 END) AS multiple_contracts,
       COUNT(CASE WHEN a.WithContract=1 AND ISNULL(l.populated,0)=0 THEN 1 END) AS flag_only,
       COUNT(CASE WHEN a.WithContract=0 AND l.populated>0 THEN 1 END) AS file_only,
       COUNT(CASE WHEN a.DepDate>a.SignOnDate THEN 1 END) AS late_departure,
       COUNT(CASE WHEN a.SignOnDate>a.SignOffDate THEN 1 END) AS reversed_service,
       COUNT(CASE WHEN a.SignOffDate>a.ArvlDate THEN 1 END) AS early_arrival,
       COUNT(CASE WHEN a.ArrConfirm=1 AND a.DepConfirm=0 THEN 1 END) AS arrival_only
FROM dbo.CrewAssignments a LEFT JOIN linked l ON l.CrewAssignmentID=a.CrewAssignmentID AND l.CrewID=a.CrewID;

WITH assignments AS (
    SELECT CrewID,MAX(CrewAssignmentID) AS last_id FROM dbo.CrewAssignments WHERE CrewID IS NOT NULL GROUP BY CrewID
), contracts AS (
    SELECT CrewID,MAX(CrewContractID) AS last_id FROM dbo.CrewContracts WHERE CrewID IS NOT NULL GROUP BY CrewID
)
SELECT 'Latest', COUNT(a.last_id) AS owners_with_assignment, COUNT(c.last_id) AS owners_with_contract,
       COUNT(CASE WHEN a.last_id IS NULL THEN 1 END) AS only_contract,
       COUNT(CASE WHEN c.last_id IS NULL THEN 1 END) AS only_assignment,
       COUNT(CASE WHEN a.last_id<>d.CrewAssignmentID THEN 1 END) AS points_elsewhere,
       COUNT(CASE WHEN a.last_id IS NOT NULL AND c.last_id IS NOT NULL AND d.CrewAssignmentID IS NULL THEN 1 END) AS missing_link
FROM assignments a FULL JOIN contracts c ON a.CrewID=c.CrewID
LEFT JOIN dbo.CrewContracts d ON d.CrewContractID=c.last_id;

SELECT 'History',COUNT(*) AS rows_total, COUNT(*)-COUNT(a.CrewAssignmentID) AS no_matching_assignment
FROM dbo.AviorHists h LEFT JOIN dbo.CrewAssignments a ON a.CrewAssignmentID=h.CrewAssignmentID AND a.CrewID=h.CrewID;

SELECT 'Replacements',COUNT(*) AS rows_total,
       COUNT(CASE WHEN r.SignOnCrewID<>i.CrewID THEN 1 END) AS wrong_joiner,
       COUNT(CASE WHEN r.SignOffCrewID<>o.CrewID THEN 1 END) AS wrong_leaver,
       COUNT(CASE WHEN r.SignOffAssignID IS NOT NULL AND o.CrewAssignmentID IS NULL THEN 1 END) AS missing_departing_assignment
FROM dbo.CrewReplacements r LEFT JOIN dbo.CrewAssignments i ON i.CrewAssignmentID=r.CrewAssignmentID
LEFT JOIN dbo.CrewAssignments o ON o.CrewAssignmentID=r.SignOffAssignID;

SELECT 'HistoryKeys', COUNT(CASE WHEN h.CrewAssignmentID=0 THEN 1 END) AS zero_key,
       COUNT(CASE WHEN h.CrewID IS NULL THEN 1 END) AS missing_owner,
       COUNT(CASE WHEN h.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM dbo.AviorHists h LEFT JOIN dbo.CrewAssignments a ON a.CrewAssignmentID=h.CrewAssignmentID;

WITH dependencies AS (
    SELECT 'Allotments' AS source_table,CrewID,CrewContractID FROM dbo.Allotments
    UNION ALL SELECT 'TempAllotments',CrewID,CrewContractID FROM dbo.TempAllotments
    UNION ALL SELECT 'PnIModels',CrewID,CrewContractID FROM dbo.PnIModels
)
SELECT source_table, COUNT(*) AS total, COUNT(d.CrewContractID) AS linked,
       COUNT(CASE WHEN d.CrewID<>c.CrewID THEN 1 END) AS different_owner
FROM dependencies d LEFT JOIN dbo.CrewContracts c ON c.CrewContractID=d.CrewContractID
GROUP BY source_table;

WITH events AS (
    SELECT a.CrewID, a.CrewAssignmentID, c.CrewContractID,
           ROW_NUMBER() OVER (PARTITION BY a.CrewID ORDER BY e.event_date DESC, c.CrewContractID DESC) AS rn
    FROM dbo.CrewContracts c JOIN dbo.CrewAssignments a ON a.CrewAssignmentID=c.CrewAssignmentID AND a.CrewID=c.CrewID
    CROSS APPLY (SELECT MAX(d) AS event_date FROM (VALUES(a.SignOnDate),(a.SignOffDate)) dates(d)) e
    WHERE e.event_date IS NOT NULL
), highest AS (
    SELECT CrewID,MAX(CrewContractID) AS last_id FROM dbo.CrewContracts GROUP BY CrewID
)
SELECT 'EventOrder',COUNT(*) AS with_event,COUNT(CASE WHEN events.CrewContractID<>highest.last_id THEN 1 END) AS different_from_highest
FROM events JOIN highest ON highest.CrewID=events.CrewID WHERE rn=1;

SELECT 'AssignmentState', COUNT(CASE WHEN DepConfirm=1 AND SignOnDate IS NULL THEN 1 END) AS no_sign_on,
       COUNT(CASE WHEN ArrConfirm=1 AND ArvlDate IS NULL THEN 1 END) AS no_arrival,
       COUNT(CASE WHEN ArrConfirm=0 AND SignOffDate IS NOT NULL THEN 1 END) AS sign_off_without_arrival_confirmation
FROM dbo.CrewAssignments;

-- A legacy history field can contain either kind of ID. Compare both with owner equality.
SELECT 'HistoryMeaning', COUNT(*) AS total,
       COUNT(CASE WHEN a.CrewAssignmentID IS NOT NULL AND c.CrewContractID IS NULL THEN 1 END) AS assignment_only,
       COUNT(CASE WHEN a.CrewAssignmentID IS NULL AND c.CrewContractID IS NOT NULL THEN 1 END) AS contract_only,
       COUNT(CASE WHEN a.CrewAssignmentID IS NOT NULL AND c.CrewContractID IS NOT NULL THEN 1 END) AS both_match,
       COUNT(CASE WHEN a.CrewAssignmentID IS NULL AND c.CrewContractID IS NULL THEN 1 END) AS neither_matches
FROM dbo.AviorHists h
LEFT JOIN dbo.CrewAssignments a ON a.CrewAssignmentID=h.CrewAssignmentID AND a.CrewID=h.CrewID
LEFT JOIN dbo.CrewContracts c ON c.CrewContractID=h.CrewAssignmentID AND c.CrewID=h.CrewID;

SELECT 'AllotmentRows', (SELECT COUNT(*) FROM dbo.Allotments) AS permanent_rows,
       (SELECT COUNT(*) FROM dbo.TempAllotments) AS temporary_rows;

SELECT 'Placeholders', COUNT(CASE WHEN c.Status=N'NO CONTRACT' THEN 1 END) AS no_contract,
       COUNT(CASE WHEN c.VesselID IS NULL THEN 1 END) AS hidden_by_admin_filter,
       COUNT(CASE WHEN c.CrewAssignmentID IS NULL AND c.Status=N'NO CONTRACT' THEN 1 END) AS unlinked_placeholder,
       COUNT(CASE WHEN c.Status=N'FINISHED CONTRACT' AND c.EndofContract IS NULL THEN 1 END) AS finished_without_end
FROM dbo.CrewContracts c;

-- Additional planning dependencies affected by legacy assignment cancellation.
SELECT t.name AS schedule_table, c.name AS column_name, ty.name AS column_type, c.is_nullable,
       c.is_identity, OBJECT_NAME(k.referenced_object_id) AS fk_target,
       COL_NAME(k.referenced_object_id,k.referenced_column_id) AS target_key
FROM sys.tables t JOIN sys.columns c ON t.object_id=c.object_id
JOIN sys.types ty ON c.user_type_id=ty.user_type_id
LEFT JOIN sys.foreign_key_columns k ON k.parent_object_id=c.object_id AND k.parent_column_id=c.column_id
WHERE t.schema_id=SCHEMA_ID('dbo') AND t.name IN ('PDOSWeeklies','EAntiPiracyWeeklies')
ORDER BY t.name,c.column_id;
