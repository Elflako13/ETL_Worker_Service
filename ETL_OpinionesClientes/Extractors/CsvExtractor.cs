using CsvHelper;
using CsvHelper.Configuration;
using ETL_OpinionesClientes.Configuration;
using ETL_OpinionesClientes.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace ETL_OpinionesClientes.Extractors;

public class CsvExtractor : IExtractor
{
    private readonly EtlSettings _settings;
    private readonly ILogger<CsvExtractor> _logger;

    public string NombreFuente => "CSV - Encuestas Internas";

    public CsvExtractor(IOptions<EtlSettings> settings, ILogger<CsvExtractor> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<IEnumerable<OpinionStaging>> ExtraerAsync(CancellationToken cancellationToken = default)
    {
        var resultados = new List<OpinionStaging>();

        if (!File.Exists(_settings.CsvPath))
        {
            _logger.LogWarning("[{Fuente}] Archivo no encontrado: {Ruta}", NombreFuente, _settings.CsvPath);
            return resultados;
        }

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null,
        };

        await using var stream = new FileStream(_settings.CsvPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, config);

        await csv.ReadAsync();
        csv.ReadHeader();

        int procesados = 0, errores = 0;

        while (await csv.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var record = csv.GetRecord<SurveyCsvRecord>();
                if (record is null) continue;

                if (!DateTime.TryParse(record.Fecha, out var fecha))
                {
                    errores++;
                    continue;
                }

                resultados.Add(new OpinionStaging
                {
                    IdOrigen = record.IdOpinion,
                    IdProducto = record.IdProducto,
                    IdCliente = string.IsNullOrWhiteSpace(record.IdCliente) ? null : record.IdCliente,
                    Canal = "EncuestaInterna",
                    TipoFuente = "CSV",
                    Fecha = fecha,
                    Comentario = record.Comentario,
                    Clasificacion = record.Clasificacion,
                    PuntajeSatisfaccion = record.PuntajeSatisfaccion
                });
                procesados++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[{Fuente}] Error procesando fila", NombreFuente);
                errores++;
            }
        }

        _logger.LogInformation("[{Fuente}] Completado. Procesados: {Ok} | Errores: {Err}",
            NombreFuente, procesados, errores);

        return resultados;
    }
}