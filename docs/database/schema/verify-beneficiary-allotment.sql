-- SQL Server 2014, .100 test database only. SELECT statements only.
-- Requires VIEW DEFINITION and read access. No individual crew or file data returned.
SELECT SERVERPROPERTY('ProductVersion') AS version, compatibility_level,
       HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','VIEW DEFINITION') AS can_read_metadata
FROM sys.databases WHERE database_id = DB_ID();

SELECT t.name, c.name, ty.name, c.max_length AS bytes, c.precision, c.scale, c.is_nullable, c.is_identity
FROM sys.tables t JOIN sys.columns c ON t.object_id=c.object_id
JOIN sys.types ty ON c.user_type_id=ty.user_type_id
WHERE t.schema_id=SCHEMA_ID('dbo') AND t.name IN ('CrewBackgrounds','Relationships','CrewPayrolls','Allotments','Allotees','TempAllotments','TempAllotees','Deductions','TempDeductions','SocialCosts','TempSocialCosts')
ORDER BY t.name,c.column_id;

SELECT 'FK', OBJECT_NAME(f.parent_object_id) AS source_table, COL_NAME(f.parent_object_id,k.parent_column_id) AS source_column,
       OBJECT_NAME(f.referenced_object_id) AS target_table, COL_NAME(f.referenced_object_id,k.referenced_column_id) AS target_column,
       f.delete_referential_action_desc, f.is_disabled, f.is_not_trusted
FROM sys.foreign_keys f JOIN sys.foreign_key_columns k ON f.object_id=k.constraint_object_id
WHERE f.parent_object_id IN (SELECT object_id FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name IN ('CrewBackgrounds','Relationships','CrewPayrolls','Allotments','Allotees','TempAllotments','TempAllotees','Deductions','TempDeductions','SocialCosts','TempSocialCosts'))
   OR f.referenced_object_id IN (SELECT object_id FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name IN ('CrewBackgrounds','Relationships','CrewPayrolls','Allotments','Allotees','TempAllotments','TempAllotees','Deductions','TempDeductions','SocialCosts','TempSocialCosts'));

SELECT 'Index', t.name, c.name, i.is_primary_key, i.is_unique, i.is_disabled, k.key_ordinal, i.index_id
FROM sys.tables t JOIN sys.indexes i ON t.object_id=i.object_id
JOIN sys.index_columns k ON i.object_id=k.object_id AND i.index_id=k.index_id
JOIN sys.columns c ON k.object_id=c.object_id AND k.column_id=c.column_id
WHERE t.schema_id=SCHEMA_ID('dbo') AND t.name IN ('CrewBackgrounds','Relationships','CrewPayrolls','Allotments','Allotees','TempAllotments','TempAllotees','Deductions','TempDeductions','SocialCosts','TempSocialCosts')
ORDER BY t.name,i.index_id,k.key_ordinal;

SELECT 'Triggers', COUNT(*) AS triggers FROM sys.triggers
WHERE parent_id IN (SELECT object_id FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name IN ('CrewBackgrounds','Relationships','CrewPayrolls','Allotments','Allotees','TempAllotments','TempAllotees','Deductions','TempDeductions','SocialCosts','TempSocialCosts'));

SELECT 'Checked on', CONVERT(date, GETDATE());
SELECT 'Beneficiaries', COUNT(*) AS records, COUNT(DISTINCT b.CrewID) AS owners,
 COUNT(*)-COUNT(p.ID) AS unresolved, COUNT(*)-COUNT(BenBday) AS missing_dob,
 COUNT(CASE WHEN BenBday>GETDATE() THEN 1 END) AS future_dob,
 COUNT(CASE WHEN DATEADD(year,DATEDIFF(year,BenBday,GETDATE()),BenBday)>GETDATE()
 THEN CASE WHEN BenAge<>DATEDIFF(year,BenBday,GETDATE())-1 THEN 1 END
 WHEN BenAge<>DATEDIFF(year,BenBday,GETDATE()) THEN 1 END) AS age_difference,
 COUNT(CASE WHEN ForOwwa=1 THEN 1 END) AS owwa, COUNT(CASE WHEN ForPhilHealth=1 THEN 1 END) AS philhealth,
 COUNT(NULLIF(LTRIM(ContactPerson),'')) AS contact_names, COUNT(NULLIF(LTRIM(BenSex),'')) AS sex_recorded
FROM dbo.CrewBackgrounds b LEFT JOIN dbo.People p ON p.ID=b.CrewID;

SELECT 'Instructions', COUNT(*) AS records, COUNT(DISTINCT a.CrewID) AS owners,
 COUNT(*)-COUNT(p.ID) AS unresolved, COUNT(NULLIF(LTRIM(AccountNo),'')) AS accounts,
 COUNT(CASE WHEN Amount<>0 THEN 1 END) AS legacy_amount,
 COUNT(CASE WHEN TotalAllotment>0 THEN 1 END) AS special_positive,
 COUNT(CASE WHEN AllotType='SPECIAL ALLOWANCE' THEN 1 END) AS special_label,
 COUNT(CASE WHEN TotalAllotment>0 AND (RegularAllotment<>0 OR ExtraAllotment<>0 OR EmergencyAllotment<>0) THEN 1 END) AS mixed,
 COUNT(CASE WHEN RegularAllotment=0 AND ExtraAllotment=0 AND EmergencyAllotment=0 AND TotalAllotment=0 THEN 1 END) AS zero_components,
 COUNT(CASE WHEN r.Relation IS NULL THEN 1 END) AS unmatched_relation
FROM dbo.CrewPayrolls a LEFT JOIN dbo.People p ON p.ID=a.CrewID
LEFT JOIN (SELECT DISTINCT Relation FROM dbo.Relationships) r ON r.Relation=a.CrewRelationship;

SELECT 'Coverage',COUNT(*) AS active_with_fleet, COUNT(b.CrewID) AS beneficiaries, COUNT(a.CrewID) AS instructions,
 COUNT(CASE WHEN a.CrewID IS NOT NULL AND b.CrewID IS NOT NULL THEN 1 END) AS both_present
FROM dbo.People p LEFT JOIN (SELECT DISTINCT CrewID FROM dbo.CrewBackgrounds) b ON p.ID=b.CrewID
LEFT JOIN (SELECT DISTINCT CrewID FROM dbo.CrewPayrolls) a ON p.ID=a.CrewID
WHERE p.EmploymentStatus='ACTIVE' AND p.FleetID IS NOT NULL;

SELECT 'Beneficiary groups', MAX(n) AS max_rows, COUNT(CASE WHEN n>1 THEN 1 END) AS multiple,
 COUNT(CASE WHEN o>1 THEN 1 END) AS multiple_owwa, COUNT(CASE WHEN h>1 THEN 1 END) AS multiple_philhealth
FROM (SELECT CrewID, COUNT(*) n, SUM(CONVERT(int,ForOwwa)) o, SUM(CONVERT(int,ForPhilHealth)) h
 FROM dbo.CrewBackgrounds WHERE CrewID IS NOT NULL GROUP BY CrewID) b;
SELECT 'Instruction groups', MAX(n) AS max_rows, COUNT(CASE WHEN n>1 THEN 1 END) AS multiple,
 COUNT(CASE WHEN n=3 THEN 1 END) AS three_rows, COUNT(CASE WHEN n>3 THEN 1 END) AS above_three,
 COUNT(CASE WHEN n>slots THEN 1 END) AS repeat_number
FROM (SELECT CrewID,COUNT(*) n, COUNT(DISTINCT AllotNumber) slots FROM dbo.CrewPayrolls
 WHERE CrewID IS NOT NULL GROUP BY CrewID) a;

SELECT 'Allotments', COUNT(*) AS records, COUNT(DISTINCT a.CrewID) AS owners,
 COUNT(*)-COUNT(a.CrewID) AS no_owner, COUNT(*)-COUNT(a.CrewContractID) AS no_contract,
 COUNT(CASE WHEN a.CrewContractID IS NOT NULL AND (c.CrewID IS NULL OR a.CrewID IS NULL OR c.CrewID<>a.CrewID) THEN 1 END) AS contract_owner_unverified,
 COUNT(DISTINCT a.AllotmentDate) AS dates
FROM dbo.Allotments a LEFT JOIN dbo.CrewContracts c ON a.CrewContractID=c.CrewContractID;
SELECT 'Allotees',COUNT(*) AS records, COUNT(*)-COUNT(a.AllotmentID) AS missing_parent,
 COUNT(*)-COUNT(d.CrewID) AS missing_child_owner,
 COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM dbo.Allotees d LEFT JOIN dbo.Allotments a ON a.AllotmentID=d.AllotmentID;
SELECT 'SocialCosts',COUNT(*) AS records, COUNT(*)-COUNT(a.AllotmentID) AS missing_parent,
 COUNT(*)-COUNT(d.CrewID) AS missing_child_owner,
 COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM dbo.SocialCosts d LEFT JOIN dbo.Allotments a ON a.AllotmentID=d.AllotmentID;
SELECT 'Deductions',COUNT(*) AS records, COUNT(*)-COUNT(a.AllotmentID) AS missing_parent,
 COUNT(*)-COUNT(d.CrewID) AS missing_child_owner,
 COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM dbo.Deductions d LEFT JOIN dbo.Allotments a ON a.AllotmentID=d.AllotmentID;

SELECT 'TempAllotments', COUNT(*) AS records, COUNT(DISTINCT a.CrewID) AS owners,
 COUNT(*)-COUNT(a.CrewID) AS no_owner, COUNT(*)-COUNT(a.CrewContractID) AS no_contract,
 COUNT(CASE WHEN a.CrewContractID IS NOT NULL AND (c.CrewID IS NULL OR a.CrewID IS NULL OR c.CrewID<>a.CrewID) THEN 1 END) AS contract_owner_unverified,
 COUNT(DISTINCT a.AllotmentDate) AS dates
FROM dbo.TempAllotments a LEFT JOIN dbo.CrewContracts c ON a.CrewContractID=c.CrewContractID;
SELECT 'TempAllotees',COUNT(*) AS records, COUNT(*)-COUNT(a.TempAllotmentID) AS missing_parent,
 COUNT(*)-COUNT(d.CrewID) AS missing_child_owner,
 COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM dbo.TempAllotees d LEFT JOIN dbo.TempAllotments a ON a.TempAllotmentID=d.TempAllotmentID;
SELECT 'TempSocialCosts',COUNT(*) AS records, COUNT(*)-COUNT(a.TempAllotmentID) AS missing_parent,
 COUNT(*)-COUNT(d.CrewID) AS missing_child_owner,
 COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM dbo.TempSocialCosts d LEFT JOIN dbo.TempAllotments a ON a.TempAllotmentID=d.TempAllotmentID;
SELECT 'TempDeductions',COUNT(*) AS records, COUNT(*)-COUNT(a.TempAllotmentID) AS missing_parent,
 COUNT(*)-COUNT(d.CrewID) AS missing_child_owner,
 COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM dbo.TempDeductions d LEFT JOIN dbo.TempAllotments a ON a.TempAllotmentID=d.TempAllotmentID;

SELECT 'Profile audit paths',
 COUNT(CASE WHEN URLAccessed LIKE '%/CrewBackground/AddCrewBackground%' THEN 1 END) AS beneficiary_add,
 COUNT(CASE WHEN URLAccessed LIKE '%/CrewBackground/EditBenificiary%' THEN 1 END) AS beneficiary_edit,
 COUNT(CASE WHEN URLAccessed LIKE '%/CrewBackground/Delete%' THEN 1 END) AS beneficiary_delete,
 COUNT(CASE WHEN URLAccessed LIKE '%/CrewPayroll/AddCrewPayroll%' THEN 1 END) AS instruction_add,
 COUNT(CASE WHEN URLAccessed LIKE '%/CrewPayroll/EditPayroll%' THEN 1 END) AS instruction_edit,
 COUNT(CASE WHEN URLAccessed LIKE '%/CrewPayroll/Delete%' THEN 1 END) AS instruction_delete
FROM dbo.Audits;

-- Separate PayrollContext on the same test instance. No connection switching.
SELECT 'Payroll FK', t.name,c.name,r.name,k.name,f.delete_referential_action_desc,f.is_disabled,f.is_not_trusted
FROM AviorPayrollDataBase.sys.foreign_keys f
JOIN AviorPayrollDataBase.sys.foreign_key_columns m ON m.constraint_object_id=f.object_id
JOIN AviorPayrollDataBase.sys.tables t ON t.object_id=m.parent_object_id
JOIN AviorPayrollDataBase.sys.columns c ON c.object_id=t.object_id AND c.column_id=m.parent_column_id
JOIN AviorPayrollDataBase.sys.tables r ON r.object_id=m.referenced_object_id
JOIN AviorPayrollDataBase.sys.columns k ON k.object_id=r.object_id AND k.column_id=m.referenced_column_id
WHERE t.name LIKE 'Crew%' OR r.name LIKE 'Crew%' OR t.name IN ('PayrollPeriods','TempPayrollPeriods','PayrollEntryHistories','AllotmentMissingCrews');

SELECT 'Periods',COUNT(*) AS completed_table_rows, COUNT(*)-COUNT(t.TempPayrollPeriodID) AS no_matching_temp
FROM AviorPayrollDataBase.dbo.PayrollPeriods p LEFT JOIN AviorPayrollDataBase.dbo.TempPayrollPeriods t ON p.TempPayrollPeriodID=t.TempPayrollPeriodID;
SELECT 'Other payroll counts',
 (SELECT COUNT(*) FROM AviorPayrollDataBase.dbo.TempPayrollPeriods) AS temp_periods,
 (SELECT COUNT(*) FROM AviorPayrollDataBase.dbo.PayrollEntryHistories) AS entry_history,
 (SELECT COUNT(*) FROM AviorPayrollDataBase.dbo.AllotmentMissingCrews) AS missing_crew_alerts;
SELECT 'CrewAllotments',COUNT(*) AS records,COUNT(DISTINCT a.CrewID) AS crew_ids,
 COUNT(*)-COUNT(w.ID) AS unresolved_people,COUNT(*)-COUNT(a.CrewContractID) AS null_contract,
 COUNT(CASE WHEN a.CrewContractID IS NOT NULL AND (c.CrewID IS NULL OR a.CrewID IS NULL OR c.CrewID<>a.CrewID) THEN 1 END) AS unverified_contract,
 COUNT(*)-COUNT(a.PayrollPeriodID) AS no_period, COUNT(*)-COUNT(d.parent_id) AS no_recipient
FROM AviorPayrollDataBase.dbo.CrewAllotments a
LEFT JOIN dbo.People w ON w.ID=a.CrewID
LEFT JOIN dbo.CrewContracts c ON c.CrewContractID=a.CrewContractID
LEFT JOIN (SELECT DISTINCT AllotmentID AS parent_id FROM AviorPayrollDataBase.dbo.CrewAllotees) d ON d.parent_id=a.AllotmentID;
SELECT 'CrewAllotees', COUNT(*) AS records, COUNT(*)-COUNT(a.AllotmentID) AS no_parent,
 COUNT(*)-COUNT(d.CrewID) AS null_crew, COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM AviorPayrollDataBase.dbo.CrewAllotees d LEFT JOIN AviorPayrollDataBase.dbo.CrewAllotments a ON a.AllotmentID=d.AllotmentID;
SELECT 'CrewSocialCosts', COUNT(*) AS records, COUNT(*)-COUNT(a.AlloteeID) AS no_parent,
 COUNT(*)-COUNT(d.CrewID) AS null_crew, COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM AviorPayrollDataBase.dbo.CrewSocialCosts d LEFT JOIN AviorPayrollDataBase.dbo.CrewAllotees a ON a.AlloteeID=d.AlloteeID;
SELECT 'CrewDeductions', COUNT(*) AS records, COUNT(*)-COUNT(a.AlloteeID) AS no_parent,
 COUNT(*)-COUNT(d.CrewID) AS null_crew, COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM AviorPayrollDataBase.dbo.CrewDeductions d LEFT JOIN AviorPayrollDataBase.dbo.CrewAllotees a ON a.AlloteeID=d.AlloteeID;
SELECT 'CrewTempAllotments',COUNT(*) AS records,COUNT(DISTINCT a.CrewID) AS crew_ids,
 COUNT(*)-COUNT(w.ID) AS unresolved_people,COUNT(*)-COUNT(a.CrewContractID) AS null_contract,
 COUNT(CASE WHEN a.CrewContractID IS NOT NULL AND (c.CrewID IS NULL OR a.CrewID IS NULL OR c.CrewID<>a.CrewID) THEN 1 END) AS unverified_contract,
 COUNT(*)-COUNT(a.TempPayrollPeriodID) AS no_period, COUNT(*)-COUNT(d.parent_id) AS no_recipient
FROM AviorPayrollDataBase.dbo.CrewTempAllotments a
LEFT JOIN dbo.People w ON w.ID=a.CrewID
LEFT JOIN dbo.CrewContracts c ON c.CrewContractID=a.CrewContractID
LEFT JOIN (SELECT DISTINCT TempAllotmentID AS parent_id FROM AviorPayrollDataBase.dbo.CrewTempAllotees) d ON d.parent_id=a.TempAllotmentID;
SELECT 'CrewTempAllotees', COUNT(*) AS records, COUNT(*)-COUNT(a.TempAllotmentID) AS no_parent,
 COUNT(*)-COUNT(d.CrewID) AS null_crew, COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM AviorPayrollDataBase.dbo.CrewTempAllotees d LEFT JOIN AviorPayrollDataBase.dbo.CrewTempAllotments a ON a.TempAllotmentID=d.TempAllotmentID;
SELECT 'CrewTempSocialCosts', COUNT(*) AS records, COUNT(*)-COUNT(a.TempAlloteeID) AS no_parent,
 COUNT(*)-COUNT(d.CrewID) AS null_crew, COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM AviorPayrollDataBase.dbo.CrewTempSocialCosts d LEFT JOIN AviorPayrollDataBase.dbo.CrewTempAllotees a ON a.TempAlloteeID=d.TempAlloteeID;
SELECT 'CrewTempDeductions', COUNT(*) AS records, COUNT(*)-COUNT(a.TempAlloteeID) AS no_parent,
 COUNT(*)-COUNT(d.CrewID) AS null_crew, COUNT(CASE WHEN d.CrewID<>a.CrewID THEN 1 END) AS conflicting_owner
FROM AviorPayrollDataBase.dbo.CrewTempDeductions d LEFT JOIN AviorPayrollDataBase.dbo.CrewTempAllotees a ON a.TempAlloteeID=d.TempAlloteeID;

SELECT 'Contract breakdown',
 COUNT(CASE WHEN a.CrewContractID=0 THEN 1 END) AS zero_id,
 COUNT(CASE WHEN c.CrewContractID IS NULL THEN 1 END) AS unresolved,
 COUNT(CASE WHEN c.CrewContractID IS NOT NULL AND c.CrewID IS NULL THEN 1 END) AS ownerless,
 COUNT(CASE WHEN c.CrewID<>a.CrewID THEN 1 END) AS other_owner,
 COUNT(a.PayrollPeriodID) AS linked_final_period,
 COUNT(CASE WHEN t.TempStatus='COMPLETED' THEN 1 END) AS in_completed_period,
 COUNT(CASE WHEN t.TempStatus='COMPLETED' AND a.AllotmentSlipSent=1 THEN 1 END) AS completed_marked_sent
FROM AviorPayrollDataBase.dbo.CrewTempAllotments a
LEFT JOIN dbo.CrewContracts c ON c.CrewContractID=a.CrewContractID
LEFT JOIN AviorPayrollDataBase.dbo.TempPayrollPeriods t ON a.TempPayrollPeriodID=t.TempPayrollPeriodID;
SELECT 'Repeat period crew',COUNT(*) AS repeated_pairs,MAX(n) AS max_rows
FROM (SELECT COUNT(*) n FROM AviorPayrollDataBase.dbo.CrewTempAllotments
 GROUP BY CrewID,TempPayrollPeriodID HAVING COUNT(*)>1) x;
SELECT 'Unresolved costs', COUNT(CASE WHEN d.CrewID=0 THEN 1 END) AS zero_id,
 COUNT(p.ID) AS resolved_different_person
FROM AviorPayrollDataBase.dbo.CrewTempSocialCosts d
JOIN AviorPayrollDataBase.dbo.CrewTempAllotees a ON a.TempAlloteeID=d.TempAlloteeID
LEFT JOIN dbo.People p ON p.ID=d.CrewID WHERE d.CrewID<>a.CrewID;
SELECT 'Relationships',COUNT(*) AS records,COUNT(DISTINCT Relation) AS distinct_labels FROM dbo.Relationships;

SELECT 'Profile edge cases',COUNT(CASE WHEN LEN(AccountNo)>12 THEN 1 END) AS exceeds_boxes,
 COUNT(CASE WHEN AccountNo IS NULL THEN 1 END) AS null_accounts,
 COUNT(CASE WHEN Amount<>0 AND RegularAllotment=0 AND ExtraAllotment=0 AND EmergencyAllotment=0 AND TotalAllotment=0 THEN 1 END) AS legacy_only,
 COUNT(CASE WHEN TotalAllotment>0 AND ISNULL(f.FleetCode,'')<>'FLEETC' THEN 1 END) AS special_outside_c,
 COUNT(CASE WHEN Amount<>RegularAllotment+ExtraAllotment+EmergencyAllotment THEN 1 END) AS amount_differs
FROM dbo.CrewPayrolls a LEFT JOIN dbo.People p ON a.CrewID=p.ID LEFT JOIN dbo.Fleets f ON p.FleetID=f.FleetID;
SELECT 'Period consistency', COUNT(CASE WHEN p.TempPayrollPeriodID<>a.TempPayrollPeriodID THEN 1 END) AS mixed_period,
 COUNT(CASE WHEN t.TempStatus='COMPLETED' AND p.PayrollPeriodID IS NULL THEN 1 END) AS completed_without_final
FROM AviorPayrollDataBase.dbo.CrewTempAllotments a
LEFT JOIN AviorPayrollDataBase.dbo.PayrollPeriods p ON p.PayrollPeriodID=a.PayrollPeriodID
LEFT JOIN AviorPayrollDataBase.dbo.TempPayrollPeriods t ON t.TempPayrollPeriodID=a.TempPayrollPeriodID;

SELECT 'Payroll column',t.name,c.name,ty.name,c.max_length,c.precision,c.scale,c.is_nullable,c.is_identity,
 i.is_primary_key,i.is_unique,i.is_disabled,k.key_ordinal
FROM AviorPayrollDataBase.sys.tables t
JOIN AviorPayrollDataBase.sys.columns c ON t.object_id=c.object_id
JOIN AviorPayrollDataBase.sys.types ty ON ty.user_type_id=c.user_type_id
LEFT JOIN AviorPayrollDataBase.sys.index_columns k ON k.object_id=t.object_id AND k.column_id=c.column_id
LEFT JOIN AviorPayrollDataBase.sys.indexes i ON i.object_id=k.object_id AND i.index_id=k.index_id
WHERE t.name IN ('CrewAllotments','CrewTempAllotments','CrewAllotees','CrewTempAllotees',
 'CrewSocialCosts','CrewTempSocialCosts','CrewDeductions','CrewTempDeductions','PayrollPeriods',
 'TempPayrollPeriods','AllotmentMissingCrews','PayrollEntryHistories','DeductionTypes')
ORDER BY t.name,c.column_id;
