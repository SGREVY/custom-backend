
using Backend_custom_test.API.Data;
using Backend_custom_test.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_custom_test.API.Endpoints;

public static class EncuestasEmpleadosEndpoints
{
    public static void MapEncuestasEmpleadosEndpoints(this WebApplication app)
    {
        // =========================================
        // ENCUESTAS DISPONIBLES PARA EL EMPLEADO
        // GET /api/encuestas/disponibles?usuarioId=1
        // =========================================
        app.MapGet("/api/encuestas/disponibles",
            async Task<IResult> (int usuarioId, ApplicationDbContext db) =>
        {
            var empleadoExiste = await db.Empleados.AnyAsync(e =>
                e.UsuarioId == usuarioId && e.Activo);

            if (!empleadoExiste)
                return Results.Forbid();

            var encuestas = await db.Encuestas
                .Where(e =>
                    e.Estado == "PUBLICADA" &&
                    !db.EncuestasParticipacion.Any(p =>
                        p.EncuestaId == e.Id &&
                        p.UsuarioId == usuarioId))
                .OrderByDescending(e => e.FechaPublicacion)
                .Select(e => new
                {
                    e.Id,
                    e.Titulo,
                    e.Descripcion,
                    e.FechaPublicacion,

                    Preguntas = db.PreguntasEncuesta
                        .Where(p => p.EncuestaId == e.Id)
                        .OrderBy(p => p.Orden)
                        .Select(p => new
                        {
                            p.Id,
                            p.Texto,
                            p.Orden,
                            p.Obligatoria,

                            Opciones = db.OpcionesEncuesta
                                .Where(o => o.PreguntaId == p.Id)
                                .OrderBy(o => o.Orden)
                                .Select(o => new
                                {
                                    o.Id,
                                    o.Texto
                                })
                                .ToList()
                        })
                        .ToList()
                })
                .ToListAsync();

            return Results.Ok(encuestas);
        });

        // =========================================
        // ENVIAR RESPUESTAS
        // POST /api/encuestas/1/responder?usuarioId=1
        // =========================================
        app.MapPost("/api/encuestas/{id:int}/responder",
            async Task<IResult> (
                int id,
                int usuarioId,
                ResponderEncuestaRequest request,
                ApplicationDbContext db) =>
        {
            var empleadoExiste = await db.Empleados.AnyAsync(e =>
                e.UsuarioId == usuarioId && e.Activo);

            if (!empleadoExiste)
                return Results.Forbid();

            var encuesta = await db.Encuestas
                .FirstOrDefaultAsync(e =>
                    e.Id == id &&
                    e.Estado == "PUBLICADA");

            if (encuesta == null)
                return Results.NotFound(
                    "La encuesta no existe o ya no está disponible.");

            var yaRespondio = await db.EncuestasParticipacion.AnyAsync(p =>
                p.EncuestaId == id &&
                p.UsuarioId == usuarioId);

            if (yaRespondio)
                return Results.Conflict(
                    "Ya has respondido esta encuesta.");

            if (request.Respuestas == null ||
                request.Respuestas.Count == 0)
                return Results.BadRequest(
                    "Debes enviar tus respuestas.");

            // Evitar responder dos veces la misma pregunta.
            var preguntasRepetidas = request.Respuestas
                .GroupBy(r => r.PreguntaId)
                .Any(g => g.Count() > 1);

            if (preguntasRepetidas)
                return Results.BadRequest(
                    "No puedes responder dos veces la misma pregunta.");

            var preguntas = await db.PreguntasEncuesta
                .Where(p => p.EncuestaId == id)
                .ToListAsync();

            // Verificar que todas las preguntas obligatorias
            // tengan una respuesta.
            var preguntasObligatorias = preguntas
                .Where(p => p.Obligatoria)
                .Select(p => p.Id)
                .ToHashSet();

            var preguntasRespondidas = request.Respuestas
                .Select(r => r.PreguntaId)
                .ToHashSet();

            if (!preguntasObligatorias.IsSubsetOf(preguntasRespondidas))
                return Results.BadRequest(
                    "Debes responder todas las preguntas obligatorias.");

            // Validar que cada respuesta pertenezca a esta encuesta
            // y que la opción corresponda a su pregunta.
            foreach (var respuesta in request.Respuestas)
            {
                var preguntaExiste = preguntas.Any(p =>
                    p.Id == respuesta.PreguntaId);

                if (!preguntaExiste)
                    return Results.BadRequest(
                        "Una de las preguntas no pertenece a esta encuesta.");

                var opcionValida = await db.OpcionesEncuesta.AnyAsync(o =>
                    o.Id == respuesta.OpcionId &&
                    o.PreguntaId == respuesta.PreguntaId);

                if (!opcionValida)
                    return Results.BadRequest(
                        "Una de las opciones no corresponde a su pregunta.");
            }

            var fecha = DateTime.SpecifyKind(
                DateTime.UtcNow,
                DateTimeKind.Unspecified);

            // Se registra la participación por separado.
            // Las respuestas no contienen UsuarioId.
            db.EncuestasParticipacion.Add(
                new EncuestaParticipacion
                {
                    EncuestaId = id,
                    UsuarioId = usuarioId,
                    FechaParticipacion = fecha
                });

            foreach (var respuesta in request.Respuestas)
            {
                db.RespuestasEncuesta.Add(
                    new RespuestaEncuesta
                    {
                        EncuestaId = id,
                        PreguntaId = respuesta.PreguntaId,
                        OpcionId = respuesta.OpcionId,
                        FechaRespuesta = fecha
                    });
            }

            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // También protege ante dos envíos simultáneos
                // gracias al índice único de participación.
                return Results.Conflict(
                    "Ya has respondido esta encuesta o no fue posible registrar tu participación.");
            }

            return Results.Ok(
                "Tus respuestas fueron registradas correctamente. ¡Gracias por participar!");
        });
    }
}

public record ResponderEncuestaRequest(
    List<RespuestaIndividualRequest> Respuestas
);

public record RespuestaIndividualRequest(
    int PreguntaId,
    int OpcionId
);
