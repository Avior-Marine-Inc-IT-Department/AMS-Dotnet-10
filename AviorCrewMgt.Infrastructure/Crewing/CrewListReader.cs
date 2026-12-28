using System.Data;
using AviorCrewMgt.Application.Authorization;
using AviorCrewMgt.Application.Crewing;
using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Crewing;

internal sealed class CrewListReader(IConfiguration configuration)
{
    public async Task<CrewListPage> ReadAsync(CrewListScope scope, CrewListQuery query, CancellationToken ct)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("The DefaultConnection connection string is missing.");
        await using var connection = new SqlConnection(connectionString);
        await using var command = connection.CreateCommand();
        var source = $"""
            FROM dbo.People p
            LEFT JOIN dbo.Ranks r ON r.RankID = p.RankID
            LEFT JOIN dbo.Fleets f ON f.FleetID = p.FleetID
            LEFT JOIN dbo.Principals pr ON pr.PrincipalID = p.PrincipalID
            LEFT JOIN dbo.Vessels v ON v.VesselID = p.VesselID
            {CrewScopeSql.Filter(command, scope)}
            """;

        // The only dynamic identifiers come from this allowlist.
        var order = query.Sort switch
        {
            "Descending" => "p.LastName DESC, p.FirstName DESC, p.MiddleName DESC",
            "First" => "p.FirstName, p.LastName",
            "Rank" => "r.RankCode, p.LastName",
            "Status" => "p.AviorStatus, p.LastName",
            "Principal" => "pr.PrincipalCode, p.LastName",
            "Alerts" => "p.TotalAlert DESC, p.LastName",
            _ => "p.LastName, p.FirstName, p.MiddleName"
        };

        var filters = new List<string>();
        void AddFilter(string column, string name, object? value, SqlDbType type)
        {
            if (value is null) return;
            filters.Add($" AND {column} = {name}");
            command.Parameters.Add(name, type).Value = value;
        }
        AddFilter("p.FleetID", "@fleet", query.Fleet, SqlDbType.Int);
        AddFilter("p.RankID", "@rank", query.Rank, SqlDbType.Int);
        AddFilter("p.PrincipalID", "@principal", query.Principal, SqlDbType.Int);
        AddFilter("p.VesselID", "@vessel", query.Vessel, SqlDbType.Int);
        AddFilter("p.AviorStatus", "@status", query.Status, SqlDbType.NVarChar);
        AddFilter("p.EmploymentStatus", "@employment", query.Employment, SqlDbType.NVarChar);
        if (query.AlertsOnly) filters.Add(" AND p.TotalAlert > 0");
        if (query.Search != null)
        {
            var terms = query.Search.Replace(',', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < terms.Length; i++)
            {
                var name = "@term" + i;
                command.Parameters.Add(name, SqlDbType.NVarChar, 120).Value = terms[i];
                filters.Add($" AND CHARINDEX({name}, CONCAT(p.LastName,' ',p.FirstName,' ',p.MiddleName,' ',p.CrewNumber,' ',p.SRNnumber)) > 0");
            }
        }
        command.Parameters.Add("@size", SqlDbType.Int).Value = query.Size;
        command.Parameters.Add("@offset", SqlDbType.BigInt).Value = (long)(query.Page - 1) * query.Size;

        // Choices come from the accessible rows before applying the user's filters.
        command.CommandText = $"""
            SELECT DISTINCT opt.FieldName, opt.OptionValue, opt.Label
            FROM (
                SELECT p.FleetID, COALESCE(f.FleetName,f.FleetCode) AS Fleet,
                       p.RankID, COALESCE(r.RankName,r.RankCode) AS RankLabel,
                       p.PrincipalID, COALESCE(pr.PrincipalName,pr.PrincipalCode) AS Principal,
                       p.VesselID, COALESCE(v.VesselName,v.VesselCode) AS Vessel,
                       p.AviorStatus, p.EmploymentStatus
                {source}
            ) s
            CROSS APPLY (VALUES
                ('Fleet',CONVERT(nvarchar(12),s.FleetID),s.Fleet),
                ('Rank',CONVERT(nvarchar(12),s.RankID),s.RankLabel),
                ('Principal',CONVERT(nvarchar(12),s.PrincipalID),s.Principal),
                ('Vessel',CONVERT(nvarchar(12),s.VesselID),s.Vessel),
                ('Status',s.AviorStatus,s.AviorStatus),
                ('Employment',s.EmploymentStatus,s.EmploymentStatus)
            ) opt(FieldName,OptionValue,Label)
            WHERE opt.OptionValue <> N'' AND opt.Label IS NOT NULL
            ORDER BY opt.Label, opt.OptionValue;

            WITH Ranked AS (
                SELECT p.ID, p.LastName, p.FirstName, p.MiddleName, p.CrewNumber,
                       r.RankCode, COALESCE(f.FleetName,f.FleetCode,CONVERT(nvarchar(12),p.FleetID)) AS Fleet,
                       pr.PrincipalCode, COALESCE(v.VesselName,v.VesselCode) AS Vessel,
                       p.AviorStatus, p.EmploymentStatus, p.TotalAlert,
                       ROW_NUMBER() OVER (ORDER BY {order}, p.ID) AS RowNum, COUNT(*) OVER () AS Total
                {source}{string.Concat(filters)}
            )
            SELECT * FROM Ranked
            CROSS APPLY (SELECT CASE WHEN @offset >= Total THEN ((Total-1)/@size)*@size ELSE @offset END AS StartAt) bounds
            WHERE RowNum > StartAt AND RowNum <= StartAt + @size
            ORDER BY RowNum;
            """;

        await connection.OpenAsync(ct);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var options = new List<CrewListOption>();
        while (await reader.ReadAsync(ct))
            options.Add(new(reader.GetString(0), reader.GetString(1), reader.GetString(2)));

        await reader.NextResultAsync(ct);
        var rows = new List<CrewListEntry>();
        var total = 0;
        string? Text(string column) => reader[column] as string;
        while (await reader.ReadAsync(ct))
        {
            total = (int)reader["Total"];
            var name = $"{Text("LastName")}, {Text("FirstName")} {Text("MiddleName")}".Trim();
            rows.Add(new((int)reader["ID"], name, Text("CrewNumber"), Text("RankCode"), Text("Fleet"),
                Text("PrincipalCode"), Text("Vessel"), Text("AviorStatus"), Text("EmploymentStatus"),
                reader["TotalAlert"] as int?));
        }
        var page = new CrewListPage(query, rows, options, total);
        return page with { Query = query with { Page = Math.Min(query.Page, page.PageCount) } };
    }
}
