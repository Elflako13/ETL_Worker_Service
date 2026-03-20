using ETL_OpinionesClientes.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ETL_OpinionesClientes.Extractors;

public class DatabaseExtractor : IExtractor
{
    private readonly string _connectionString;
    private readonly ILogger<DatabaseExtractor> _logger;

    public string NombreFuente => "Base de Datos Relacional - webReviews";

    public DatabaseExtractor(IConfiguration configuration, ILogger<DatabaseExtractor> logger)
    {
        _connectionString = configuration.GetConnectionString("SourceDb")
            ?? throw new InvalidOperationException("ConnectionString 'SourceDb' no configurada.");
        _logger = logger;
    }

    public async Task<IEnumerable<OpinionStaging>> ExtraerAsync(CancellationToken cancellationToken = default)
    {
        var resultados = new List<OpinionStaging>();

        _logger.LogInformation("[{Fuente}] Conectando a base de datos...", NombreFuente);

        const string query = """
            SELECT
                idReview, idCliente, idProducto, fecha, comentario, rating,
                CASE
                    WHEN rating >= 4 THEN 'Positiva'
                    WHEN rating = 3  THEN 'Neutra'
                    ELSE                  'Negativa'
                END AS clasificacion
            FROM webReviews
            WHERE fecha IS NOT NULL
            ORDER BY fecha DESC
            """;

        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(query, connection);
            command.CommandTimeout = 60;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            int procesados = 0;
            while (await reader.ReadAsync(cancellationToken))
            {
                resultados.Add(new OpinionStaging
                {
                    IdOrigen = reader["idReview"].ToString()!,
                    IdProducto = reader["idProducto"].ToString()!,
                    IdCliente = reader["idCliente"] == DBNull.Value ? null : reader["idCliente"].ToString(),
                    Canal = "Web",
                    TipoFuente = "BDRelacional",
                    Fecha = Convert.ToDateTime(reader["fecha"]),
                    Comentario = reader["comentario"]?.ToString() ?? string.Empty,
                    Clasificacion = reader["clasificacion"].ToString()!,
                    PuntajeSatisfaccion = reader["rating"] == DBNull.Value ? null : Convert.ToDecimal(reader["rating"])
                });
                procesados++;
            }

            _logger.LogInformation("[{Fuente}] Completado. Registros: {Total}", NombreFuente, procesados);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{Fuente}] Error al consultar la BD", NombreFuente);
        }

        return resultados;
    }
}