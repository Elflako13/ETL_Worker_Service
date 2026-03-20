using ETL_OpinionesClientes.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ETL_OpinionesClientes.Services;

public class DataLoader
{
    private readonly string _connectionString;
    private readonly ILogger<DataLoader> _logger;

    public DataLoader(IConfiguration configuration, ILogger<DataLoader> logger)
    {
        _connectionString = configuration.GetConnectionString("TargetDW")
            ?? throw new InvalidOperationException("ConnectionString 'TargetDW' no configurada.");
        _logger = logger;
    }

    public async Task CargarAsync(IEnumerable<OpinionStaging> registros, CancellationToken cancellationToken = default)
    {
        var lista = registros.ToList();
        if (!lista.Any())
        {
            _logger.LogWarning("[DataLoader] No hay registros para cargar.");
            return;
        }

        _logger.LogInformation("[DataLoader] Iniciando carga de {Total} registros...", lista.Count);

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        int insertados = 0, omitidos = 0;

        foreach (var item in lista)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var idTiempo = await ObtenerOCrearDimTiempoAsync(connection, item.Fecha, cancellationToken);
                var idFuente = await ObtenerOCrearDimFuenteAsync(connection, item.TipoFuente, item.Canal, cancellationToken);

                var idSentimiento = item.Clasificacion switch
                {
                    "Positiva" => 3,
                    "Negativa" => 1,
                    _ => 2
                };

                const string insertFact = """
                    IF NOT EXISTS (SELECT 1 FROM FACT_OPINIONES WHERE IdComentarioOrigen = @IdOrigen)
                    INSERT INTO FACT_OPINIONES
                        (IdTiempo, IdProducto, IdCliente, IdFuente, IdSentimiento,
                         PuntajeSatisfaccion, Comentario, IdComentarioOrigen)
                    VALUES
                        (@IdTiempo, @IdProducto, @IdCliente, @IdFuente, @IdSentimiento,
                         @Puntaje, @Comentario, @IdOrigen)
                    """;

                await using var cmd = new SqlCommand(insertFact, connection);
                cmd.Parameters.AddWithValue("@IdOrigen", item.IdOrigen);
                cmd.Parameters.AddWithValue("@IdTiempo", idTiempo);
                cmd.Parameters.AddWithValue("@IdProducto", item.IdProducto);
                cmd.Parameters.AddWithValue("@IdCliente", (object?)item.IdCliente ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@IdFuente", idFuente);
                cmd.Parameters.AddWithValue("@IdSentimiento", idSentimiento);
                cmd.Parameters.AddWithValue("@Puntaje", (object?)item.PuntajeSatisfaccion ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Comentario", item.Comentario);

                var filas = await cmd.ExecuteNonQueryAsync(cancellationToken);
                if (filas > 0) insertados++;
                else omitidos++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[DataLoader] Error insertando registro {Id}", item.IdOrigen);
                omitidos++;
            }
        }

        _logger.LogInformation("[DataLoader] Finalizado. Insertados: {Ins} | Omitidos: {Om}", insertados, omitidos);
    }

    private static async Task<int> ObtenerOCrearDimTiempoAsync(SqlConnection conn, DateTime fecha, CancellationToken ct)
    {
        const string select = "SELECT IdTiempo FROM DIM_TIEMPO WHERE Fecha = @Fecha";
        await using var sel = new SqlCommand(select, conn);
        sel.Parameters.AddWithValue("@Fecha", fecha.Date);
        var existing = await sel.ExecuteScalarAsync(ct);
        if (existing is not null) return (int)existing;

        const string insert = """
            INSERT INTO DIM_TIEMPO (Fecha, Dia, Mes, NombreMes, Trimestre, Anio, Semana)
            OUTPUT INSERTED.IdTiempo
            VALUES (@Fecha, @Dia, @Mes, @NombreMes, @Trimestre, @Anio, @Semana)
            """;
        await using var ins = new SqlCommand(insert, conn);
        ins.Parameters.AddWithValue("@Fecha", fecha.Date);
        ins.Parameters.AddWithValue("@Dia", fecha.Day);
        ins.Parameters.AddWithValue("@Mes", fecha.Month);
        ins.Parameters.AddWithValue("@NombreMes", fecha.ToString("MMMM", new System.Globalization.CultureInfo("es-ES")));
        ins.Parameters.AddWithValue("@Trimestre", (fecha.Month - 1) / 3 + 1);
        ins.Parameters.AddWithValue("@Anio", fecha.Year);
        ins.Parameters.AddWithValue("@Semana", System.Globalization.ISOWeek.GetWeekOfYear(fecha));
        return (int)(await ins.ExecuteScalarAsync(ct))!;
    }

    private static async Task<string> ObtenerOCrearDimFuenteAsync(SqlConnection conn, string tipoFuente, string canal, CancellationToken ct)
    {
        var idFuente = $"{tipoFuente[..Math.Min(3, tipoFuente.Length)].ToUpper()}-{canal[..Math.Min(3, canal.Length)].ToUpper()}";

        const string select = "SELECT IdFuente FROM DIM_FUENTE WHERE IdFuente = @Id";
        await using var sel = new SqlCommand(select, conn);
        sel.Parameters.AddWithValue("@Id", idFuente);
        var existing = await sel.ExecuteScalarAsync(ct);
        if (existing is not null) return idFuente;

        const string insert = """
            INSERT INTO DIM_FUENTE (IdFuente, TipoFuente, Canal, FechaCarga)
            VALUES (@Id, @Tipo, @Canal, @Fecha)
            """;
        await using var ins = new SqlCommand(insert, conn);
        ins.Parameters.AddWithValue("@Id", idFuente);
        ins.Parameters.AddWithValue("@Tipo", tipoFuente);
        ins.Parameters.AddWithValue("@Canal", canal);
        ins.Parameters.AddWithValue("@Fecha", DateTime.Today);
        await ins.ExecuteNonQueryAsync(ct);
        return idFuente;
    }
}