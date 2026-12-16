using System.Data;
using Microsoft.Data.SqlClient;

namespace FreelanceOps.Api.Data;

public class DbConnectionFactory(IConfiguration config)
{
    private readonly string _cs = config.GetConnectionString("FreelanceOps")!;
    public IDbConnection Create() => new SqlConnection(_cs);
    
}