-- Run only on the .100 test database with VIEW DEFINITION. SQL Server 2014.
-- Catalog, lookup labels and aggregates only. No crew identifiers or file payloads returned.
SELECT SERVERPROPERTY('ProductVersion') AS version, compatibility_level,
       HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','VIEW DEFINITION') AS can_read_metadata
FROM sys.databases WHERE database_id = DB_ID();

SELECT t.name, c.name, ty.name, c.max_length AS bytes, c.is_nullable, c.is_identity
FROM sys.tables t JOIN sys.columns c ON t.object_id=c.object_id
JOIN sys.types ty ON c.user_type_id=ty.user_type_id
WHERE t.schema_id=SCHEMA_ID('dbo') AND t.name IN ('CrewDocs','DocTypes','DocCategories','DocuFiles','CrewMedHists','CrewPerfHists','MedDocFiles','PerfDocFiles','PDOSMasterLists','EAntiPiracies','VaccineLists')
ORDER BY t.name,c.column_id;

SELECT OBJECT_NAME(f.parent_object_id) AS source_table, COL_NAME(f.parent_object_id,k.parent_column_id) AS source_column,
       OBJECT_NAME(f.referenced_object_id) AS target_table, COL_NAME(f.referenced_object_id,k.referenced_column_id) AS target_column,
       f.delete_referential_action_desc, f.is_disabled, f.is_not_trusted
FROM sys.foreign_keys f JOIN sys.foreign_key_columns k ON f.object_id=k.constraint_object_id
WHERE OBJECT_NAME(f.parent_object_id) IN ('CrewDocs','DocTypes','DocCategories','DocuFiles','CrewMedHists','CrewPerfHists','MedDocFiles','PerfDocFiles','PDOSMasterLists','EAntiPiracies','VaccineLists') OR OBJECT_NAME(f.referenced_object_id) IN ('CrewDocs','DocTypes','DocCategories','DocuFiles','CrewMedHists','CrewPerfHists','MedDocFiles','PerfDocFiles','PDOSMasterLists','EAntiPiracies','VaccineLists');

SELECT t.name, c.name, i.is_primary_key, i.is_unique, i.is_disabled, k.key_ordinal
FROM sys.tables t JOIN sys.indexes i ON t.object_id=i.object_id
JOIN sys.index_columns k ON i.object_id=k.object_id AND i.index_id=k.index_id
JOIN sys.columns c ON k.object_id=c.object_id AND k.column_id=c.column_id
WHERE t.name IN ('CrewDocs','DocTypes','DocCategories','DocuFiles','CrewMedHists','CrewPerfHists','MedDocFiles','PerfDocFiles','PDOSMasterLists','EAntiPiracies','VaccineLists') OR (t.name='People' AND i.is_primary_key=1)
ORDER BY t.name,i.index_id,k.key_ordinal;

SELECT COUNT(*) AS triggers FROM sys.triggers WHERE OBJECT_NAME(parent_id) IN ('CrewDocs','DocTypes','DocCategories','DocuFiles','CrewMedHists','CrewPerfHists','MedDocFiles','PerfDocFiles','PDOSMasterLists','EAntiPiracies','VaccineLists');

SELECT c.DocCategoryID,c.DocCategoryName, COUNT(t.DocTypeID) AS types,
       SUM(CONVERT(int,t.Expirable)) AS expirable
FROM dbo.DocCategories c LEFT JOIN dbo.DocTypes t ON t.DocCategoryID=c.DocCategoryID
GROUP BY c.DocCategoryID,c.DocCategoryName ORDER BY c.DocCategoryID;

SELECT DocTypeID,DocTypeName,DocCategoryID,Expirable FROM dbo.DocTypes
WHERE DocTypeID IN (104,105,1230,1231,1068,1274,1577,103,110,111,121,123,173,1002,1023,1070,1247,1397);

WITH files AS (
    SELECT CrewDocID, COUNT(*) AS n, SUM(CASE WHEN DATALENGTH(Content)>0 THEN 1 ELSE 0 END) AS populated
    FROM dbo.DocuFiles GROUP BY CrewDocID
)
SELECT d.DocCategoryID, COUNT(*) AS docs, COUNT(*)-COUNT(d.CrewID) AS no_owner,
       COUNT(*)-COUNT(d.DocTypeID) AS no_type,
       SUM(CASE WHEN t.DocCategoryID<>d.DocCategoryID THEN 1 ELSE 0 END) AS mismatched,
       SUM(CASE WHEN f.n>1 THEN 1 ELSE 0 END) AS multiple_files,
       SUM(CASE WHEN d.WithUpload=1 AND ISNULL(f.populated,0)=0 THEN 1 ELSE 0 END) AS flag_only,
       SUM(CASE WHEN d.WithUpload=0 AND f.populated>0 THEN 1 ELSE 0 END) AS unflagged,
       SUM(CASE WHEN d.IssueDate IS NULL AND d.Expiration IS NOT NULL THEN 1 ELSE 0 END) AS expiry_only
FROM dbo.CrewDocs d LEFT JOIN dbo.DocTypes t ON t.DocTypeID=d.DocTypeID
LEFT JOIN files f ON f.CrewDocID=d.CrewDocID
GROUP BY d.DocCategoryID ORDER BY d.DocCategoryID;

SELECT FileType, CASE WHEN ContentType IN ('application/pdf','image/jpeg','image/png','application/vnd.ms-excel')
                      THEN LOWER(ContentType) ELSE 'other/unknown' END AS media,
       COUNT(*) AS files, SUM(CASE WHEN ISNULL(DATALENGTH(Content),0)=0 THEN 1 ELSE 0 END) AS empty_files
FROM dbo.DocuFiles
GROUP BY FileType, CASE WHEN ContentType IN ('application/pdf','image/jpeg','image/png','application/vnd.ms-excel')
                        THEN LOWER(ContentType) ELSE 'other/unknown' END;

SELECT COUNT(*) AS documents, COUNT(DISTINCT DocCategoryID) AS categories FROM dbo.CrewDocs;
SELECT COUNT(*) AS crew_types, SUM(CONVERT(int,Expirable)) AS expirable_types
FROM dbo.DocTypes WHERE DocCategoryID IN (1,2,3,4,5,6,7,8,9,10,11,12,15);
SELECT COUNT(*) AS repeated_owner_type_pairs FROM (
    SELECT CrewID,DocTypeID FROM dbo.CrewDocs WHERE CrewID IS NOT NULL AND DocTypeID IS NOT NULL
    GROUP BY CrewID,DocTypeID HAVING COUNT(*)>1
) AS repeated;
