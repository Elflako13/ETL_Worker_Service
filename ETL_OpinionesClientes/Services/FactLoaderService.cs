using ETL_OpinionesClientes.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ETL_OpinionesClientes.Services;


public class FactLoaderService
{
    private readonly DWContext _context;
    private readonly ILogger<FactLoaderService> _logger;

    public FactLoaderService(DWContext context, ILogger<FactLoaderService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LimpiarFactOpinionesAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("=== Iniciando limpieza de FACT_OPINIONES ===");

        var total = await _context.Database
            .ExecuteSqlRawAsync("TRUNCATE TABLE FACT_OPINIONES", ct);

        _logger.LogInformation("=== FACT_OPINIONES limpiada correctamente ===");
    }
}