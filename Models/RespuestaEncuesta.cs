namespace Backend_custom_test.API.Models;

public class RespuestaEncuesta
{
    public int Id { get; set; }

    public int EncuestaId { get; set; }

    public int PreguntaId { get; set; }

    public int OpcionId { get; set; }

    public DateTime FechaRespuesta { get; set; } = DateTime.UtcNow;
}