namespace SocialCommentsApi.Models;

public class SocialCommentDto
{
    public string IdComment { get; set; } = string.Empty;
    public string? IdCliente { get; set; }
    public string IdProducto { get; set; } = string.Empty;
    public string Fuente { get; set; } = string.Empty;
    public string Fecha { get; set; } = string.Empty;
    public string Comentario { get; set; } = string.Empty;
}

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public int Total { get; set; }
    public string Fuente { get; set; } = "SocialCommentsApi";
    public T? Data { get; set; }
    public string? Error { get; set; }
}