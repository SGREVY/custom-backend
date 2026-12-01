namespace Backend_custom_test.API.Models;

public class PreguntaEncuesta
{
    public int Id { get; set; }

    public int EncuestaId { get; set; }

    public string Texto { get; set; } = string.Empty;

    public int Orden { get; set; }

    public bool Obligatoria { get; set; } = true;
}