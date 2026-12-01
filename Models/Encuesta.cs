namespace Backend_custom_test.API.Models;

public class Encuesta
{
    public int Id { get; set; }

    public string Titulo { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    // BORRADOR, PUBLICADA o CERRADA
    public string Estado { get; set; } = "BORRADOR";

    public int MinimoRespuestas { get; set; } = 5;

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public DateTime? FechaPublicacion { get; set; }

    public DateTime? FechaCierre { get; set; }
}