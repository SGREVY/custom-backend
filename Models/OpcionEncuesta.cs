namespace Backend_custom_test.API.Models;

public class OpcionEncuesta
{
    public int Id { get; set; }

    public int PreguntaId { get; set; }

    public string Texto { get; set; } = string.Empty;

    public int Orden { get; set; }
}