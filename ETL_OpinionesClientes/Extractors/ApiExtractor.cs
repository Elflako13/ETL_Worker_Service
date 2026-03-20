using ETL_OpinionesClientes.Configuration;
using ETL_OpinionesClientes.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ETL_OpinionesClientes.Extractors;

public class ApiExtractor : IExtractor
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly EtlSettings _settings;
    private readonly ILogger<ApiExtractor> _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public string NombreFuente => "API REST - Redes Sociales";

    public ApiExtractor(
        IHttpClientFactory httpClientFactory,
        IOptions<EtlSettings> settings,
        ILogger<ApiExtractor> logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<IEnumerable<OpinionStaging>> ExtraerAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[{Fuente}] Conectando a {Url}/api/comments", NombreFuente, _settings.ApiBaseUrl);

        try
        {
            var client = _httpClientFactory.CreateClient("ApiCliente");
            client.DefaultRequestHeaders.Remove("X-Api-Key");
            client.DefaultRequestHeaders.Add("X-Api-Key", _settings.ApiKey);

            var response = await client.GetAsync("/api/comments", cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var apiResp = JsonSerializer.Deserialize<ApiResponse<List<SocialCommentApiDto>>>(json, _jsonOptions);

            if (apiResp is null || !apiResp.Success || apiResp.Data is null)
            {
                _logger.LogWarning("[{Fuente}] La API devolvio respuesta vacia.", NombreFuente);
                return Enumerable.Empty<OpinionStaging>();
            }

            var resultados = apiResp.Data.Select(c => new OpinionStaging
            {
                IdOrigen = c.IdComment,
                IdProducto = c.IdProducto,
                IdCliente = string.IsNullOrWhiteSpace(c.IdCliente) ? null : c.IdCliente,
                Canal = c.Fuente,
                TipoFuente = "API_REST",
                Fecha = DateTime.TryParse(c.Fecha, out var f) ? f : DateTime.Today,
                Comentario = c.Comentario,
                Clasificacion = ClasificarComentario(c.Comentario),
                PuntajeSatisfaccion = null
            }).ToList();

            _logger.LogInformation("[{Fuente}] Completado. Registros: {Total}", NombreFuente, resultados.Count);
            return resultados;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{Fuente}] Error conectando a la API.", NombreFuente);
            return Enumerable.Empty<OpinionStaging>();
        }
    }

    private static string ClasificarComentario(string comentario)
    {
        if (string.IsNullOrWhiteSpace(comentario)) return "Neutra";
        var lower = comentario.ToLowerInvariant();
        string[] positivas = ["excelente", "bueno", "perfecto", "recomendable", "genial", "calidad", "satisfecho", "feliz"];
        string[] negativas = ["malo", "pesimo", "terrible", "roto", "lento", "problema", "falla", "peor", "horrible"];
        if (negativas.Any(lower.Contains)) return "Negativa";
        if (positivas.Any(lower.Contains)) return "Positiva";
        return "Neutra";
    }
}

internal class ApiResponse<T>
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("total")] public int Total { get; set; }
    [JsonPropertyName("data")] public T? Data { get; set; }
}

internal class SocialCommentApiDto
{
    [JsonPropertyName("idComment")] public string IdComment { get; set; } = string.Empty;
    [JsonPropertyName("idCliente")] public string? IdCliente { get; set; }
    [JsonPropertyName("idProducto")] public string IdProducto { get; set; } = string.Empty;
    [JsonPropertyName("fuente")] public string Fuente { get; set; } = string.Empty;
    [JsonPropertyName("fecha")] public string Fecha { get; set; } = string.Empty;
    [JsonPropertyName("comentario")] public string Comentario { get; set; } = string.Empty;
}