using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ETL_OpinionesClientes.Models;

public class DimTiempo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int IdTiempo { get; set; }
    public DateTime Fecha { get; set; }
    public int Dia { get; set; }
    public int Mes { get; set; }
    public string NombreMes { get; set; } = string.Empty;
    public int Trimestre { get; set; }
    public int Anio { get; set; }
    public int Semana { get; set; }
}

public class DimProducto
{
    [Key]
    public string IdProducto { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Categoria { get; set; }
}

public class DimCliente
{
    [Key]
    public string IdCliente { get; set; } = string.Empty;
    public string? Nombre { get; set; }
    public string? Email { get; set; }
    public string? Pais { get; set; }
    public string? TipoCliente { get; set; }
}

public class DimFuente
{
    [Key]
    public string IdFuente { get; set; } = string.Empty;
    public string TipoFuente { get; set; } = string.Empty;
    public string Canal { get; set; } = string.Empty;
    public DateTime? FechaCarga { get; set; }
}

public class DimSentimiento
{
    [Key]
    public int IdSentimiento { get; set; }
    public string Clasificacion { get; set; } = string.Empty;
    public int Valor { get; set; }
}

public class FactOpinion
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int IdOpinion { get; set; }
    public int IdTiempo { get; set; }
    public string IdProducto { get; set; } = string.Empty;
    public string IdCliente { get; set; } = string.Empty;
    public string IdFuente { get; set; } = string.Empty;
    public int IdSentimiento { get; set; }
    public string? Comentario { get; set; }
    public decimal PuntajeSatisfaccion { get; set; }
    public string? IdComentarioOrigen { get; set; }
}