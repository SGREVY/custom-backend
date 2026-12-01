namespace Backend_custom_test.API.Models;

public class EncuestaParticipacion
{
    public int Id { get; set; }

    public int EncuestaId { get; set; }

    public int UsuarioId { get; set; }

    public DateTime FechaParticipacion { get; set; } = DateTime.UtcNow;
}