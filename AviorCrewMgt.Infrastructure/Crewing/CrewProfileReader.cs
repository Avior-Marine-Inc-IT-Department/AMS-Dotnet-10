using System.Data;
using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Crewing;

internal sealed class CrewProfileReader(IConfiguration configuration) : ICrewProfileReader
{
    private const string PictureFilter = "f.PersonID = p.ID AND f.FileType = 1 AND DATALENGTH(f.Content) > 0";

    public Task<ScopedCrewResult<CrewProfile>?> ReadAsync(int id, CrewListScope scope, CancellationToken ct)
    {
        bool includeNumbers = CrewProfileAccess.CanReadGovernmentNumbers(scope);
        var fields = $"""
            p.CrewNumber, p.SRNnumber, p.LastName, p.FirstName, p.MiddleName, p.Bday, p.BPlace,
            p.Gender, p.CivilStatus, p.MotherMaiden, p.Address, p.City, p.EmailAddress, p.ContactNumber,
            p.AviorStatus, p.CrewStatus, p.Availability, p.Selected, p.Planned, p.Remarks, p.ExtraRemark,
            r.RankID, r.RankCode, r.RankName, fl.FleetCode, fl.FleetName,
            pr.PrincipalID, pr.PrincipalCode, pr.PrincipalName, v.VesselID, v.VesselCode, v.VesselName,
            CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.PhotoFiles f WHERE {PictureFilter})
                THEN 1 ELSE 0 END AS bit) AS HasPhoto
            {(includeNumbers ? ", p.SSS, p.PhilHealth, p.Pagibig, p.TIN" : "")}
            """;
        const string joins = """
            LEFT JOIN dbo.Ranks r ON r.RankID = p.RankID
            LEFT JOIN dbo.Fleets fl ON fl.FleetID = p.FleetID
            LEFT JOIN dbo.Principals pr ON pr.PrincipalID = p.PrincipalID
            LEFT JOIN dbo.Vessels v ON v.VesselID = p.VesselID
            """;
        return ReadOneAsync(id, scope, fields, joins, row => MapProfile(row, includeNumbers), ct);
    }

    public Task<ScopedCrewResult<CrewPhoto>?> ReadPhotoAsync(int id, CrewListScope scope, CancellationToken ct)
    {
        var join = $"""
            CROSS APPLY (
                SELECT TOP (1) f.Content, f.ContentType FROM dbo.PhotoFiles f
                WHERE {PictureFilter} ORDER BY f.FileId DESC
            ) photo
            """;
        return ReadOneAsync(id, scope, "photo.Content, photo.ContentType", join,
            row => new CrewPhoto((byte[])row["Content"], row["ContentType"] as string), ct);
    }

    private async Task<ScopedCrewResult<T>?> ReadOneAsync<T>(
        int id, CrewListScope scope, string fields, string joins, Func<SqlDataReader, T> map, CancellationToken ct)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("The DefaultConnection connection string is missing.");
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        var principal = scope is CrewListScope.ForPrincipals ? "accessScope.EffectivePrincipalID" : "NULL";
        command.CommandText = $"""
            SELECT p.ID, p.EmploymentStatus, p.FleetID, {principal} AS EffectivePrincipalID, {fields}
            FROM dbo.People p
            {joins}
            {CrewScopeSql.Filter(command, scope)} AND p.ID = @id
            """;
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        await connection.OpenAsync(ct);
        await using var row = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, ct);
        if (!await row.ReadAsync(ct)) return null;

        var target = new CrewProfileTarget((int)row["ID"], row["EmploymentStatus"] as string,
            row["FleetID"] as int?, row["EffectivePrincipalID"] as int?);
        return new ScopedCrewResult<T>(target, map(row));
    }

    private static CrewProfile MapProfile(SqlDataReader row, bool includeNumbers)
    {
        string? Text(string name) => row[name] as string;
        DateOnly? Date(string name) => row[name] is DateTime value ? DateOnly.FromDateTime(value) : null;
        CrewPlacement? Placement(string name) =>
            row[name + "ID"] is int id && Text(name + "Code") is string code
                ? new CrewPlacement(id, code, Text(name + "Name")) : null;

        return new CrewProfile
        {
            Id = (int)row["ID"],
            AmsNumber = Text("CrewNumber"),
            Srn = Text("SRNnumber"),
            LastName = (string)row["LastName"],
            FirstName = (string)row["FirstName"],
            MiddleName = (string)row["MiddleName"],
            BirthDate = Date("Bday"),
            BirthPlace = Text("BPlace"),
            Gender = Text("Gender"),
            CivilStatus = Text("CivilStatus"),
            MothersMaidenName = Text("MotherMaiden"),
            Address = Text("Address"),
            City = Text("City"),
            Email = Text("EmailAddress"),
            ContactNumber = Text("ContactNumber"),
            Rank = Placement("Rank"),
            Fleet = Placement("Fleet"),
            Principal = Placement("Principal"),
            Vessel = Placement("Vessel"),
            AviorStatus = Text("AviorStatus"),
            EmploymentStatus = Text("EmploymentStatus"),
            CrewStatus = Text("CrewStatus"),
            Availability = Date("Availability"),
            SelectedForPlanning = (bool)row["Selected"],
            Planned = (bool)row["Planned"],
            Remarks = Text("Remarks"),
            RemarksDescription = Text("ExtraRemark"),
            GovernmentNumbers = includeNumbers
                ? new GovernmentNumbers(Text("SSS"), Text("PhilHealth"), Text("Pagibig"), Text("TIN")) : null,
            HasPhoto = (bool)row["HasPhoto"]
        };
    }
}
