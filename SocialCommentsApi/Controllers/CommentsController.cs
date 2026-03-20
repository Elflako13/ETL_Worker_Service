using Microsoft.AspNetCore.Mvc;
using SocialCommentsApi.Models;
using SocialCommentsApi.Services;

namespace SocialCommentsApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CommentsController : ControllerBase
{
    private readonly SocialCommentRepository _repo;
    private readonly ILogger<CommentsController> _logger;

    public CommentsController(SocialCommentRepository repo, ILogger<CommentsController> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? fuente = null, CancellationToken ct = default)
    {
        try
        {
            var comments = await _repo.GetAllAsync(fuente, ct);
            return Ok(new ApiResponse<List<SocialCommentDto>>
            {
                Success = true,
                Total = comments.Count,
                Data = comments
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en GET /api/comments");
            return StatusCode(500, new ApiResponse<List<SocialCommentDto>>
            {
                Success = false,
                Error = "Error interno al obtener comentarios."
            });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id, CancellationToken ct = default)
    {
        try
        {
            var comment = await _repo.GetByIdAsync(id, ct);
            if (comment is null)
                return NotFound(new ApiResponse<SocialCommentDto>
                {
                    Success = false,
                    Error = $"Comentario '{id}' no encontrado."
                });

            return Ok(new ApiResponse<SocialCommentDto>
            {
                Success = true,
                Total = 1,
                Data = comment
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en GET /api/comments/{Id}", id);
            return StatusCode(500, new ApiResponse<SocialCommentDto>
            {
                Success = false,
                Error = "Error interno al buscar el comentario."
            });
        }
    }

    [HttpGet("status")]
    public async Task<IActionResult> Status(CancellationToken ct = default)
    {
        try
        {
            var sample = await _repo.GetAllAsync(ct: ct);
            return Ok(new
            {
                status = "OK",
                timestamp = DateTime.Now,
                totalRegistros = sample.Count,
                bd = "opinionesClientes - socialComments",
                mensaje = "API operativa y BD accesible."
            });
        }
        catch
        {
            return StatusCode(503, new { status = "ERROR", mensaje = "No se pudo conectar a la BD." });
        }
    }
}