namespace ETL_OpinionesClientes.Models;

public class OpinionStaging
{
    public string IdOrigen { get; set; } = string.Empty;
    public string IdProducto { get; set; } = string.Empty;
    public string? IdCliente { get; set; }
    public string Canal { get; set; } = string.Empty;
    public string TipoFuente { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public string Comentario { get; set; } = string.Empty;
    public string Clasificacion { get; set; } = string.Empty;
    public decimal? PuntajeSatisfaccion { get; set; }
}

public class SurveyCsvRecord
{
    public string IdOpinion { get; set; } = string.Empty;
    public string IdCliente { get; set; } = string.Empty;
    public string IdProducto { get; set; } = string.Empty;
    public string Fecha { get; set; } = string.Empty;
    public string Comentario { get; set; } = string.Empty;
    public string Clasificacion { get; set; } = string.Empty;
    public decimal PuntajeSatisfaccion { get; set; }
    public string Fuente { get; set; } = string.Empty;
}

public class SocialCsvRecord
{
    public string IdComment { get; set; } = string.Empty;
    public string? IdCliente { get; set; }
    public string IdProducto { get; set; } = string.Empty;
    public string Fuente { get; set; } = string.Empty;
    public string Fecha { get; set; } = string.Empty;
    public string Comentario { get; set; } = string.Empty;
}