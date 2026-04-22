using CsvHelper;
using CsvHelper.Configuration;
using ETL_OpinionesClientes.Data;
using ETL_OpinionesClientes.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace ETL_OpinionesClientes.Services;

/// <summary>
/// Servicio responsable de cargar las tablas de dimensión del DW
/// desde los archivos CSV fuente. Se ejecuta antes del ciclo ETL principal.
/// </summary>
public class DimLoaderService
{
    private readonly DWContext _context;
    private readonly ILogger<DimLoaderService> _logger;

    public DimLoaderService(DWContext context, ILogger<DimLoaderService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task CargarTodasLasDimensionesAsync(string csvBasePath, CancellationToken ct = default)
    {
        _logger.LogInformation("=== Iniciando carga de dimensiones ===");
        await CargarDimSentimientoAsync(ct);
        await CargarDimProductoAsync(Path.Combine(csvBasePath, "products.csv"), ct);
        await CargarDimClienteAsync(Path.Combine(csvBasePath, "clients.csv"), ct);
        await CargarDimTiempoDesdeEncuestasAsync(Path.Combine(csvBasePath, "surveys_part1.csv"), ct);
        await CargarDimFuenteAsync(ct);
        _logger.LogInformation("=== Carga de dimensiones completada ===");
    }

    // ── DIM_SENTIMIENTO ──────────────────────────────────────────
    private async Task CargarDimSentimientoAsync(CancellationToken ct)
    {
        if (await _context.DimSentimientos.AnyAsync(cancellationToken: ct))
        {
            _logger.LogInformation("[DIM_SENTIMIENTO] Ya contiene datos, se omite.");
            return;
        }

        var sentimientos = new List<DimSentimiento>
        {
            new() { IdSentimiento = 1, Clasificacion = "Negativa", Valor = 1 },
            new() { IdSentimiento = 2, Clasificacion = "Neutra",   Valor = 0 },
            new() { IdSentimiento = 3, Clasificacion = "Positiva", Valor = 2 },
        };

        await _context.DimSentimientos.AddRangeAsync(sentimientos, ct);
        await _context.SaveChangesAsync(ct);
        _logger.LogInformation("[DIM_SENTIMIENTO] Cargados: {Total}", sentimientos.Count);
    }

    // ── DIM_PRODUCTO ─────────────────────────────────────────────
    private async Task CargarDimProductoAsync(string filePath, CancellationToken ct)
    {
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("[DIM_PRODUCTO] Archivo no encontrado: {Ruta}", filePath);
            return;
        }

        var existentes = await _context.DimProductos
            .Select(p => p.IdProducto).ToListAsync(cancellationToken: ct);

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null,
            HeaderValidated = null
        };

        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, config);

        var records = csv.GetRecords<ProductCsvRecord>().ToList();

        var nuevos = records
            .Where(r => !existentes.Contains(r.IdProducto.ToString()))
            .Select(r => new DimProducto
            {
                IdProducto = r.IdProducto.ToString(),
                Nombre = r.Nombre?.Trim() ?? $"Producto_{r.IdProducto}",
                Categoria = r.Categoria?.Trim()
            }).ToList();

        if (nuevos.Any())
        {
            await _context.DimProductos.AddRangeAsync(nuevos, ct);
            await _context.SaveChangesAsync(ct);
        }
        _logger.LogInformation("[DIM_PRODUCTO] Nuevos: {Nuevos} | Ya existían: {Existentes}",
            nuevos.Count, existentes.Count);
    }

    // ── DIM_CLIENTE ──────────────────────────────────────────────
    private async Task CargarDimClienteAsync(string filePath, CancellationToken ct)
    {
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("[DIM_CLIENTE] Archivo no encontrado: {Ruta}", filePath);
            return;
        }

        var existentes = await _context.DimClientes
            .Select(c => c.IdCliente).ToListAsync(cancellationToken: ct);

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null,
            HeaderValidated = null
        };

        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, config);

        var records = csv.GetRecords<ClientCsvRecord>().ToList();

        var nuevos = records
            .Where(r => !existentes.Contains(r.IdCliente.ToString()))
            .Select(r => new DimCliente
            {
                IdCliente = r.IdCliente.ToString(),
                Nombre = r.Nombre?.Trim(),
                Email = r.Email?.Trim()
            }).ToList();

        if (nuevos.Any())
        {
            await _context.DimClientes.AddRangeAsync(nuevos, ct);
            await _context.SaveChangesAsync(ct);
        }
        _logger.LogInformation("[DIM_CLIENTE] Nuevos: {Nuevos} | Ya existían: {Existentes}",
            nuevos.Count, existentes.Count);
    }

    // ── DIM_TIEMPO ───────────────────────────────────────────────
    private async Task CargarDimTiempoDesdeEncuestasAsync(string filePath, CancellationToken ct)
    {
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("[DIM_TIEMPO] Archivo no encontrado: {Ruta}", filePath);
            return;
        }

        var existentes = await _context.DimTiempos
            .Select(t => t.Fecha.Date).ToListAsync(cancellationToken: ct);

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null,
            HeaderValidated = null
        };

        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, config);

        var records = csv.GetRecords<SurveyCsvRecord>().ToList();

        var fechas = records
            .Where(r => DateTime.TryParse(r.Fecha, out _))
            .Select(r => DateTime.Parse(r.Fecha).Date)
            .Distinct()
            .Where(f => !existentes.Contains(f))
            .Select(f => new DimTiempo
            {
                Fecha = f,
                Dia = f.Day,
                Mes = f.Month,
                NombreMes = f.ToString("MMMM", new CultureInfo("es-ES")),
                Trimestre = (f.Month - 1) / 3 + 1,
                Anio = f.Year,
                Semana = ISOWeek.GetWeekOfYear(f)
            }).ToList();

        if (fechas.Any())
        {
            await _context.DimTiempos.AddRangeAsync(fechas, ct);
            await _context.SaveChangesAsync(ct);
        }
        _logger.LogInformation("[DIM_TIEMPO] Nuevas fechas: {Nuevas} | Ya existían: {Existentes}",
            fechas.Count, existentes.Count);
    }

    // ── DIM_FUENTE ───────────────────────────────────────────────
    private async Task CargarDimFuenteAsync(CancellationToken ct)
    {
        var fuentes = new List<DimFuente>
        {
            new() { IdFuente = "CSV-ENC", TipoFuente = "CSV",        Canal = "EncuestaInterna", FechaCarga = DateTime.Today },
            new() { IdFuente = "BDR-WEB", TipoFuente = "BDRelacional", Canal = "Web",           FechaCarga = DateTime.Today },
            new() { IdFuente = "API-INS", TipoFuente = "API_REST",   Canal = "Instagram",       FechaCarga = DateTime.Today },
            new() { IdFuente = "API-TWI", TipoFuente = "API_REST",   Canal = "Twitter",         FechaCarga = DateTime.Today },
        };

        var existentes = await _context.DimFuentes
            .Select(f => f.IdFuente).ToListAsync(cancellationToken: ct);

        var nuevas = fuentes.Where(f => !existentes.Contains(f.IdFuente)).ToList();

        if (nuevas.Any())
        {
            await _context.DimFuentes.AddRangeAsync(nuevas, ct);
            await _context.SaveChangesAsync(ct);
        }
        _logger.LogInformation("[DIM_FUENTE] Nuevas: {Nuevas} | Ya existían: {Existentes}",
            nuevas.Count, existentes.Count);
    }
}


public class ProductCsvRecord
{
    public int IdProducto { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
}

public class ClientCsvRecord
{
    public int IdCliente { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}