using Microsoft.Data.SqlClient;

namespace AviorCrewMgt.Infrastructure.Administration;

internal sealed class AccessConnectionFactory(IConfiguration configuration)
{
    public SqlConnection Create() => new(configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection is missing."));
}
