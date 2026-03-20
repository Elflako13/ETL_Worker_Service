namespace SocialCommentsApi.Configuration;

public class ApiKeyMiddleware
{
    private const string API_KEY_HEADER = "X-Api-Key";
    private readonly RequestDelegate _next;
    private readonly IConfiguration _config;
    private readonly ILogger<ApiKeyMiddleware> _logger;

    public ApiKeyMiddleware(RequestDelegate next, IConfiguration config, ILogger<ApiKeyMiddleware> logger)
    {
        _next = next;
        _config = config;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/swagger"))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(API_KEY_HEADER, out var receivedKey))
        {
            _logger.LogWarning("Petición sin API Key desde {IP}", context.Connection.RemoteIpAddress);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "API Key requerida." });
            return;
        }

        var expectedKey = _config["ApiSettings:ApiKey"];
        if (!string.Equals(receivedKey, expectedKey, StringComparison.Ordinal))
        {
            _logger.LogWarning("API Key inválida desde {IP}", context.Connection.RemoteIpAddress);
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = "API Key inválida." });
            return;
        }

        await _next(context);
    }
}