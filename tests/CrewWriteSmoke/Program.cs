using F = AviorCrewMgt.Application.Crewing.Writes.CrewChangedField;
using AviorCrewMgt.Infrastructure.Crewing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using AviorCrewMgt.Application.Crewing.Writes;
using System.Security.Cryptography;
if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Requires SQL Server LocalDB on Windows.");
var local = new SqlConnectionStringBuilder { DataSource = @"(localdb)\MSSQLLocalDB", IntegratedSecurity = true, Pooling = false };
using var master = new SqlConnection(local.ConnectionString);
await master.OpenAsync();
var db = "CrewWriteSmoke" + Guid.NewGuid().ToString("N");
using var ddl = master.CreateCommand();
ddl.CommandText = "CREATE DATABASE [" + db + "]";
await ddl.ExecuteNonQueryAsync();
try
{
    local.InitialCatalog = db;
    using var setup = new SqlConnection(local.ConnectionString);
    await setup.OpenAsync();
    async Task<object> Sql(string sql)
    {
        using var cmd = setup.CreateCommand();
        cmd.CommandText = sql;
        return await cmd.ExecuteScalarAsync();
    }
    await Sql("""
CREATE TABLE People(ID int primary key, EmploymentStatus nvarchar(20),FleetID int,PrincipalID int,AviorStatus nvarchar(20),RowVersion rowversion,Address nvarchar(95),City nvarchar(95),Remarks nvarchar(30),Inactive bit);
CREATE TABLE CrewAssignments(CrewAssignmentID int,CrewID int,SignOnDate date,SignOffDate date);
CREATE TABLE CrewContracts(CrewContractID int,CrewID int,CrewAssignmentID int,PrincipalID int);
CREATE TABLE Fleets(FleetID int,FleetCode nvarchar(10));
CREATE TABLE Groups(Id int primary key,Name nvarchar(50));
CREATE TABLE ApplicationUserGroups(UserId nvarchar(128),GroupId int);
CREATE TABLE ApplicationRoleGroups(GroupId int,RoleId int);
CREATE TABLE AspNetRoles(Id int,Name nvarchar(50));
CREATE TABLE AspNetUserRoles(UserId nvarchar(128),RoleId int);
CREATE TABLE AspNetUserClaims(User_Id nvarchar(128),ClaimType nvarchar(128),ClaimValue nvarchar(128));
INSERT Groups VALUES(1,'SuperAdmins'),(2,'FleetA');
INSERT ApplicationUserGroups VALUES('admin',1),('ops',2);
INSERT Fleets VALUES(2,'FleetA'),(8,'SPI');
INSERT AspNetRoles VALUES(1,'Query'),(2,'Training');
INSERT AspNetUserRoles VALUES('query',1),('training',2);
INSERT People(ID,EmploymentStatus,FleetID,PrincipalID,AviorStatus,Address,City,Inactive)
VALUES(1,'ACTIVE',2,3,'ON-BOARD','OLD','CITY',0),(2,'ACTIVE',8,1046,'ASSIGNED','OLD','CITY',0);
""");
    await Sql(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CreateGroupPrincipalScope.sql")));
    await Sql(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "002_CrewWriteAudit.sql")));
    var cfg = new ConfigurationBuilder().AddInMemoryCollection().Build();
    cfg["ConnectionStrings:DefaultConnection"] = local.ConnectionString;
    cfg["CrewWrites:ReceiptKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    var store = new AviorCrewMgt.Infrastructure.Crewing.CrewWriteStore(cfg);
    var service = new CrewWriteService(store, TimeProvider.System, new Activity());
    async Task<ChangeAddress> Change(int id = 1) => new(new(Guid.NewGuid(), id, Convert.ToBase64String((byte[])await Sql($"SELECT RowVersion FROM People WHERE ID={id}"))), " new ", "CITY");
    void Check(bool ok) { if (!ok) throw new Exception("Test failed"); }
    async Task<CrewWriteOutcome> Run(string user, ChangeAddress c) => (await service.ChangeAddressAsync(user, c, default)).Outcome;
    var a = await Change();
    var b = await Change();
    Check(await Run("query", a) == CrewWriteOutcome.Forbidden);
    Check(await Run("training", a) == CrewWriteOutcome.Forbidden);
    Check(await Run("training", await Change(2)) == CrewWriteOutcome.Applied);
    Check(await Run("ops", await Change(2)) == CrewWriteOutcome.Unavailable);
    var results = await Task.WhenAll(Run("ops", a), Run("admin", b));
    Check(results.Count(o => o == CrewWriteOutcome.Applied) == 1 && results.Count(o => o == CrewWriteOutcome.Conflict) == 1);
    var win = results[0] == CrewWriteOutcome.Applied ? a : b;
    var actor = win == a ? "ops" : "admin";
    Check(await Run(actor, win) == CrewWriteOutcome.Applied);
    Check(await Run(actor, win with { City = "OTHER" }) == CrewWriteOutcome.Conflict);
    Check((int)await Sql("SELECT COUNT(*) FROM AviorCrewWriteAudit WHERE CrewId=1") == 1);
    Check(await Run("ops", await Change()) == CrewWriteOutcome.Unchanged);
    await Sql("INSERT AspNetUserClaims VALUES('ops','AviorCrewMgt.PrincipalBoundary','4')");
    Check(await Run("ops", await Change()) == CrewWriteOutcome.Unavailable);
    await Sql("DELETE FROM AspNetUserClaims WHERE User_Id='ops'");
    await Sql("ALTER TABLE AviorCrewWriteAudit ADD CONSTRAINT force_failure CHECK (CrewId<>1 OR ChangedFields='Address')");
    var before = await Change();
    Check(await Run("admin", before with { City = "OTHER" }) == CrewWriteOutcome.Failed);
    Check((await Change()).Request.ExpectedVersion == before.Request.ExpectedVersion);
    await Sql("ALTER TABLE AviorCrewWriteAudit DROP CONSTRAINT force_failure; UPDATE People SET Remarks='NRE' WHERE ID=1");
    Check(await Run("ops", await Change()) == CrewWriteOutcome.Applied);
    Check((int)await Sql("SELECT COUNT(*) FROM People WHERE ID=1 AND Inactive=0 AND EmploymentStatus='INACTIVE'") == 1);
    await Sql("""
        ALTER TABLE People ADD LastName nvarchar(50),FirstName nvarchar(50),MiddleName nvarchar(50),SRNnumber nvarchar(10),
        SeaCrewNumber nvarchar(12),Bday date,Age int,BPlace nvarchar(50),Gender nvarchar(50),CivilStatus nvarchar(50),
        MotherMaiden nvarchar(50),ContactNumber nvarchar(50),EmailAddress nvarchar(max),SSS nvarchar(10),PhilHealth nvarchar(12),
        Pagibig nvarchar(12),TIN nvarchar(12),CrewStatus nvarchar(max),Availability date,RankID int,VesselID int,ExtraRemark nvarchar(max);
        ALTER TABLE CrewContracts ADD Status nvarchar(50),RankID int,FleetID int,StartofContract date,EndofContract date,DateSigned date;
        ALTER TABLE CrewAssignments ADD RankID int,FleetID int,DepDate date,ArvlDate date,AviorStatus nvarchar(50);
        CREATE TABLE PhotoFiles(FileId int identity,PersonID int,FileType int,FileName nvarchar(255),ContentType nvarchar(100),Content varbinary(max));
        CREATE TABLE Principals(PrincipalID int,PrincipalName nvarchar(50));
        CREATE TABLE Ranks(RankID int,RankCode nvarchar(6));
        CREATE TABLE Vessels(VesselID int,VesselName nvarchar(50),FleetID int,PrincipalOfficerID int,PrincipalRatingID int,Principal_PrincipalID int);
        CREATE TABLE DocTypes(DocTypeID int,DocCategoryID int,DocTypeName nvarchar(50));
        CREATE TABLE CrewRemarks(CrewID int,Remarks nvarchar(max),ExtraRemarks nvarchar(max),PrincipalAvior nvarchar(50),Date date,DocTypeID int,HigherLicense nvarchar(max));
        CREATE TABLE NREs(CrewID int,CrewName nvarchar(max),RankID int,RankName nvarchar(50),PrincipalID int,PrincipalName nvarchar(50),VesselID int,VesselName nvarchar(50),NREDate date,NREReason nvarchar(max),NREType nvarchar(50));
        INSERT Principals VALUES(3,'P');
        INSERT Ranks VALUES(1,'A'),(2,'B');
        """);
    await Sql("""
        UPDATE People SET SRNnumber='0000000001' WHERE ID=1;
        INSERT People(ID,EmploymentStatus,FleetID,PrincipalID,AviorStatus) VALUES(3,'ACTIVE',2,3,'ON-VACATION');
        INSERT CrewAssignments(CrewAssignmentID,CrewID) VALUES(10,3);
        INSERT CrewContracts(CrewContractID,CrewID,CrewAssignmentID,Status) VALUES(20,3,10,'NO CONTRACT');
        """);
    var personal = new PersonalDetailsService(store, TimeProvider.System, new Activity(), new ProfilePhotoDecoder());
    async Task<CrewWriteResult> Save(string actorId, int id, CrewOperation op, Dictionary<F, string> fields, string kind = null, ProfilePhoto file = null)
        => await personal.SaveAsync(actorId, new((await Change(id)).Request, op, fields, kind, Picture: file), default);
    Check(await personal.CapabilitiesAsync("admin", 3, true, default) == (true, true));
    Check(await personal.CapabilitiesAsync("ops", 3, false, default) == (true, false));
    Check(await personal.CapabilitiesAsync("query", 3, true, default) == (true, false));
    Check(await personal.CapabilitiesAsync("training", 3, true, default) == (false, false));
    Check(await personal.CapabilitiesAsync("training", 2, true, default) == (true, true));
    Check(await personal.ChoicesAsync("ops", 3, F.FleetID, default) == null);
    Check(await personal.ChoicesAsync("query", 3, F.Remarks, default) == null);
    Check((await personal.ChoicesAsync("admin", 3, F.PrincipalID, default)).Single().Id == 3);
    var details = CrewOperation.PersonalDetails;
    Check((await Save("query", 3, details, new() { [F.City] = "X" })).Outcome == CrewWriteOutcome.Forbidden);
    Check((await Save("training", 2, details, new() { [F.MotherMaiden] = "X" })).Outcome == CrewWriteOutcome.Forbidden);
    Check((await Save("training", 2, details, new() { [F.FirstName] = "A" })).Outcome == CrewWriteOutcome.Applied);
    var applied = await Save("ops", 3, details, new() { [F.SRNnumber] = "0000000001", [F.SSS] = "0123456789", [F.Bday] = "2000-02-29" });
    Check(applied.Outcome == CrewWriteOutcome.Applied && applied.Warnings == CrewWarning.DuplicateSrn);
    Check(await personal.RevealAsync("query", 3, F.SSS, default) == "0123456789");
    Check(!(await personal.OpenAsync("ops", 3, default)).Values.ContainsKey(F.SSS));
    Check((await Save("ops", 3, CrewOperation.Placement, new() { [F.RankID] = "1" })).Outcome == CrewWriteOutcome.Applied);
    Check((int)await Sql("SELECT RankID FROM CrewAssignments WHERE CrewID=3") == 1);
    await Sql("UPDATE CrewContracts SET Status='FINISHED CONTRACT' WHERE CrewID=3");
    Check((await Save("admin", 3, CrewOperation.Placement, new() { [F.RankID] = "2" })).Outcome == CrewWriteOutcome.Applied);
    Check((int)await Sql("SELECT RankID FROM CrewContracts WHERE CrewID=3") == 1);
    await Sql("UPDATE CrewContracts SET CrewAssignmentID=NULL WHERE CrewID=3");
    Check((await Save("admin", 3, CrewOperation.Placement, new() { [F.RankID] = "1" })).Warnings == CrewWarning.ServiceLink);
    Check((await personal.BrokenLinksAsync("admin", default)).Contains(3));
    Check((await personal.BrokenLinksAsync("ops", default)).Count == 0);
    var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
    Check((await Save("ops", 3, CrewOperation.Photo, new(), file: new(null, null, png))).Outcome == CrewWriteOutcome.Applied);
    var opened = await personal.OpenAsync("ops", 3, default);
    await Sql("UPDATE PhotoFiles SET Content=0x0102");
    Check((await Save("ops", 3, CrewOperation.Photo, new(), file: new(opened.PictureId, opened.Digest, png))).Outcome == CrewWriteOutcome.Conflict);
    Check((await Save("ops", 3, CrewOperation.Remark, new() { [F.Remarks] = "NRE", [F.ExtraRemark] = "test" }, "FOR AVIOR")).Outcome == CrewWriteOutcome.Applied);
    Check((int)await Sql("SELECT COUNT(*) FROM NREs WHERE CrewID=3") == 1);
    Check((await Save("ops", 3, CrewOperation.Remark, new() { [F.Remarks] = null, [F.ExtraRemark] = null })).Outcome == CrewWriteOutcome.Forbidden);
    Check((await Save("ops", 3, details, new() { [F.City] = "TEST" })).Outcome == CrewWriteOutcome.Applied);
    Check((await Save("admin", 3, CrewOperation.Remark, new() { [F.Remarks] = null, [F.ExtraRemark] = null })).Outcome == CrewWriteOutcome.Applied);
    Check((string)await Sql("SELECT EmploymentStatus FROM People WHERE ID=3") == "INACTIVE");
    Console.WriteLine("LocalDB role, race, receipt, rollback and NRE checks passed");
}
finally
{
    ddl.CommandText = "DROP DATABASE [" + db + "]";
    await ddl.ExecuteNonQueryAsync();
}
class Activity : ICrewWriteActivity { public void Record(CrewOperation op, Guid id, string actor, int crew, CrewWriteOutcome outcome) => Console.WriteLine(actor + " " + outcome); }
