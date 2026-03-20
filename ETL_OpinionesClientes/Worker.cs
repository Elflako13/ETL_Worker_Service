using ETL_OpinionesClientes.Configuration;
using ETL_OpinionesClientes.Extractors;
using ETL_OpinionesClientes.Models;
using ETL_OpinionesClientes.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace ETL_OpinionesClientes;

public class Worker : BackgroundService
{
    private readonly IEnumerable<IExtractor> _extractors;
    private readonly DataLoader _dataLoader;
    private readonly EtlSettings _settings;
    private readonly ILogger<Worker> _logger;

    public Worker(
        IEnumerable<IExtractor> extractors,
        DataLoader dataLoader,
        IOptions<EtlSettings> settings,
        ILogger<Worker> logger)
    {
        _extractors = extractors;
        _dataLoader = dataLoader;
        _settings = settings.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("=== ETL Worker Service iniciado. Intervalo: {Min} min ===",
            _settings.IntervalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            await EjecutarCicloEtlAsync(stoppingToken);
            _logger.LogInformation("Proxima ejecucion en {Min} minutos.", _settings.IntervalMinutes);
            await Task.Delay(TimeSpan.FromMinutes(_settings.IntervalMinutes), stoppingToken);
        }

        _logger.LogInformation("=== ETL Worker Service detenido. ===");
    }

    private async Task EjecutarCicloEtlAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        _logger.LogInformation("─── Inicio de ciclo ETL: {Hora} ───", DateTime.Now);

        var todosLosRegistros = new List<OpinionStaging>();

        var tareas = _extractors.Select(async extractor =>
        {
            try
            {
                return await extractor.ExtraerAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en extractor: {Nombre}", extractor.NombreFuente);
                return Enumerable.Empty<OpinionStaging>();
            }
        });

        var resultados = await Task.WhenAll(tareas);
        foreach (var resultado in resultados)
            todosLosRegistros.AddRange(resultado);

        _logger.LogInformation("Total registros extraidos: {Total}", todosLosRegistros.Count);

        await _dataLoader.CargarAsync(todosLosRegistros, ct);

        sw.Stop();
        _logger.LogInformation("─── Ciclo ETL completado en {Ms} ms ───", sw.ElapsedMilliseconds);
    }
}