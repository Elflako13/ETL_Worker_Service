using Microsoft.Data.SqlClient;
using SocialCommentsApi.Models;

namespace SocialCommentsApi.Services;

public class SocialCommentRepository
{
    private readonly string _connectionString;
    private readonly ILogger<SocialCommentRepository> _logger;

    public SocialCommentRepository(IConfiguration configuration, ILogger<SocialCommentRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("SourceDb")
            ?? throw new InvalidOperationException("ConnectionString 'SourceDb' no configurada.");
        _logger = logger;
    }

    public async Task<List<SocialCommentDto>> GetAllAsync(string? fuente = null, CancellationToken ct = default)
    {
        var results = new List<SocialCommentDto>();

        var query = fuente is not null
            ? "SELECT idComment, idCliente, idProducto, fuente, fecha, comentario FROM socialComments WHERE fuente = @Fuente ORDER BY fecha DESC"
            : "SELECT idComment, idCliente, idProducto, fuente, fecha, comentario FROM socialComments ORDER BY fecha DESC";

        try
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(query, conn);

            if (fuente is not null)
                cmd.Parameters.AddWithValue("@Fuente", fuente);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                results.Add(MapRow(reader));

            _logger.LogInformation("GetAll completado. Registros: {Total}", results.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error consultando socialComments");
            throw;
        }

        return results;
    }

    public async Task<SocialCommentDto?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        try
        {
            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(
                "SELECT idComment, idCliente, idProducto, fuente, fecha, comentario FROM socialComments WHERE idComment = @Id",
                conn);
            cmd.Parameters.AddWithValue("@Id", id);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
                return MapRow(reader);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error buscando comentario {Id}", id);
            throw;
        }

        return null;
    }

    private static SocialCommentDto MapRow(SqlDataReader r) => new()
    {
        IdComment = r["idComment"].ToString()!,
        IdCliente = r["idCliente"] == DBNull.Value ? null : r["idCliente"].ToString(),
        IdProducto = r["idProducto"].ToString()!,
        Fuente = r["fuente"].ToString()!,
        Fecha = r["fecha"] == DBNull.Value ? DateTime.Today.ToString("yyyy-MM-dd")
                 : Convert.ToDateTime(r["fecha"]).ToString("yyyy-MM-dd"),
        Comentario = r["comentario"] == DBNull.Value ? string.Empty : r["comentario"].ToString()!
    };
}