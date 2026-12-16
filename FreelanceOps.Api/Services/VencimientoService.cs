using System.Data;
using Dapper;
using FreelanceOps.Api.Data;
using FreelanceOps.Api.DTOs;

namespace FreelanceOps.Api.Services;

public class VencimientoService(DbConnectionFactory factory)
{
    public async Task<IEnumerable<VencimientoProximoDto>> ListarProximosAsync(int dias)
    {
        if (dias < 0 || dias > 3650)
            throw new ArgumentException("Los días deben estar entre 0 y 3650.");

        using var cn = factory.Create();

        return await cn.QueryAsync<VencimientoProximoDto>(
            "dbo.sp_ProximosVencimientos",
            new { Dias = dias },
            commandType: CommandType.StoredProcedure);
    }
}
