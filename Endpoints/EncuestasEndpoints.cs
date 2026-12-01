
using Backend_custom_test.API.Data;
using Backend_custom_test.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_custom_test.API.Endpoints;

public static class EncuestasEndpoints
{
    public static void MapEncuestasEndpoints(this WebApplication app)
    {
        // =========================================
        // LISTAR ENCUESTAS DE RH
        // GET /api/encuestas/rh?usuarioId=1
        // =========================================
        app.MapGet("/api/encuestas/rh",
            async Task<IResult> (int usuarioId, ApplicationDbContext db) =>
        {
            if (!await EsRH(db, usuarioId))
                return Results.Forbid();

            var encuestas = await db.Encuestas
                .OrderByDescending(e => e.FechaCreacion)
                .Select(e => new
                {
                    e.Id,
                    e.Titulo,
                    e.Descripcion,
                    e.Estado,
                    e.MinimoRespuestas,
                    e.FechaCreacion,
                    e.FechaPublicacion,
                    e.FechaCierre,
                    TotalPreguntas = db.PreguntasEncuesta
                        .Count(p => p.EncuestaId == e.Id),
                    TotalParticipantes = db.EncuestasParticipacion
                        .Count(p => p.EncuestaId == e.Id)
                })
                .ToListAsync();

            return Results.Ok(encuestas);
        });

        // =========================================
        // CREAR ENCUESTA
        // POST /api/encuestas?usuarioId=1
        // =========================================
        app.MapPost("/api/encuestas",
            async Task<IResult> (
                int usuarioId,
                CrearEncuestaRequest request,
                ApplicationDbContext db) =>
        {
            if (!await EsRH(db, usuarioId))
                return Results.Forbid();

            if (string.IsNullOrWhiteSpace(request.Titulo))
                return Results.BadRequest("El título es obligatorio.");

            if (request.MinimoRespuestas < 1)
                return Results.BadRequest("El mínimo de respuestas debe ser al menos 1.");

            var encuesta = new Encuesta
            {
                Titulo = request.Titulo.Trim(),
                Descripcion = request.Descripcion?.Trim() ?? "",
                Estado = "BORRADOR",
                MinimoRespuestas = request.MinimoRespuestas,
                FechaCreacion = FechaActual()
            };

            db.Encuestas.Add(encuesta);
            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                mensaje = "Encuesta creada correctamente.",
                encuesta.Id
            });
        });

        // =========================================
        // CONSULTAR ENCUESTA CON PREGUNTAS Y OPCIONES
        // GET /api/encuestas/1?usuarioId=1
        // =========================================
        app.MapGet("/api/encuestas/{id:int}",
            async Task<IResult> (
                int id,
                int usuarioId,
                ApplicationDbContext db) =>
        {
            if (!await EsRH(db, usuarioId))
                return Results.Forbid();

            var encuesta = await db.Encuestas
                .FirstOrDefaultAsync(e => e.Id == id);

            if (encuesta == null)
                return Results.NotFound("Encuesta no encontrada.");

            var preguntas = await db.PreguntasEncuesta
                .Where(p => p.EncuestaId == id)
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
                            o.Texto,
                            o.Orden
                        })
                        .ToList()
                })
                .ToListAsync();

            return Results.Ok(new
            {
                encuesta.Id,
                encuesta.Titulo,
                encuesta.Descripcion,
                encuesta.Estado,
                encuesta.MinimoRespuestas,
                encuesta.FechaCreacion,
                encuesta.FechaPublicacion,
                encuesta.FechaCierre,
                Preguntas = preguntas
            });
        });

        // =========================================
        // EDITAR DATOS GENERALES DE ENCUESTA
        // PUT /api/encuestas/1?usuarioId=1
        // =========================================
        app.MapPut("/api/encuestas/{id:int}",
            async Task<IResult> (
                int id,
                int usuarioId,
                EditarEncuestaRequest request,
                ApplicationDbContext db) =>
        {
            if (!await EsRH(db, usuarioId))
                return Results.Forbid();

            var encuesta = await db.Encuestas
                .FirstOrDefaultAsync(e => e.Id == id);

            if (encuesta == null)
                return Results.NotFound("Encuesta no encontrada.");

            if (encuesta.Estado != "BORRADOR")
                return Results.BadRequest(
                    "Solo puedes editar encuestas en BORRADOR.");

            if (string.IsNullOrWhiteSpace(request.Titulo))
                return Results.BadRequest("El título es obligatorio.");

            if (request.MinimoRespuestas < 1)
                return Results.BadRequest("El mínimo debe ser al menos 1.");

            encuesta.Titulo = request.Titulo.Trim();
            encuesta.Descripcion = request.Descripcion?.Trim() ?? "";
            encuesta.MinimoRespuestas = request.MinimoRespuestas;

            await db.SaveChangesAsync();

            return Results.Ok("Encuesta actualizada correctamente.");
        });

        // =========================================
        // AGREGAR PREGUNTA CON OPCIONES
        // POST /api/encuestas/1/preguntas?usuarioId=1
        // =========================================
        app.MapPost("/api/encuestas/{id:int}/preguntas",
            async Task<IResult> (
                int id,
                int usuarioId,
                PreguntaEncuestaRequest request,
                ApplicationDbContext db) =>
        {
            if (!await EsRH(db, usuarioId))
                return Results.Forbid();

            var encuesta = await db.Encuestas
                .FirstOrDefaultAsync(e => e.Id == id);

            if (encuesta == null)
                return Results.NotFound("Encuesta no encontrada.");

            if (encuesta.Estado != "BORRADOR")
                return Results.BadRequest(
                    "No puedes agregar preguntas después de publicar.");

            if (string.IsNullOrWhiteSpace(request.Texto))
                return Results.BadRequest("El texto de la pregunta es obligatorio.");

            var opciones = LimpiarOpciones(request.Opciones);

            if (opciones.Count < 2)
                return Results.BadRequest(
                    "Cada pregunta necesita al menos dos opciones diferentes.");

            var orden = await db.PreguntasEncuesta
                .Where(p => p.EncuestaId == id)
                .CountAsync();

            var pregunta = new PreguntaEncuesta
            {
                EncuestaId = id,
                Texto = request.Texto.Trim(),
                Orden = orden + 1,
                Obligatoria = request.Obligatoria
            };

            db.PreguntasEncuesta.Add(pregunta);
            await db.SaveChangesAsync();

            for (int i = 0; i < opciones.Count; i++)
            {
                db.OpcionesEncuesta.Add(new OpcionEncuesta
                {
                    PreguntaId = pregunta.Id,
                    Texto = opciones[i],
                    Orden = i + 1
                });
            }

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                mensaje = "Pregunta agregada correctamente.",
                pregunta.Id
            });
        });

        // =========================================
        // EDITAR PREGUNTA Y SUS OPCIONES
        // PUT /api/encuestas/preguntas/1?usuarioId=1
        // =========================================
        app.MapPut("/api/encuestas/preguntas/{preguntaId:int}",
            async Task<IResult> (
                int preguntaId,
                int usuarioId,
                PreguntaEncuestaRequest request,
                ApplicationDbContext db) =>
        {
            if (!await EsRH(db, usuarioId))
                return Results.Forbid();

            var pregunta = await db.PreguntasEncuesta
                .FirstOrDefaultAsync(p => p.Id == preguntaId);

            if (pregunta == null)
                return Results.NotFound("Pregunta no encontrada.");

            var encuesta = await db.Encuestas
                .FirstOrDefaultAsync(e => e.Id == pregunta.EncuestaId);

            if (encuesta == null)
                return Results.NotFound("Encuesta no encontrada.");

            if (encuesta.Estado != "BORRADOR")
                return Results.BadRequest(
                    "No puedes editar preguntas después de publicar.");

            if (string.IsNullOrWhiteSpace(request.Texto))
                return Results.BadRequest("El texto de la pregunta es obligatorio.");

            var opciones = LimpiarOpciones(request.Opciones);

            if (opciones.Count < 2)
                return Results.BadRequest(
                    "La pregunta necesita al menos dos opciones diferentes.");

            pregunta.Texto = request.Texto.Trim();
            pregunta.Obligatoria = request.Obligatoria;

            var opcionesAnteriores = await db.OpcionesEncuesta
                .Where(o => o.PreguntaId == preguntaId)
                .ToListAsync();

            db.OpcionesEncuesta.RemoveRange(opcionesAnteriores);

            for (int i = 0; i < opciones.Count; i++)
            {
                db.OpcionesEncuesta.Add(new OpcionEncuesta
                {
                    PreguntaId = preguntaId,
                    Texto = opciones[i],
                    Orden = i + 1
                });
            }

            await db.SaveChangesAsync();

            return Results.Ok("Pregunta actualizada correctamente.");
        });

        // =========================================
        // ELIMINAR PREGUNTA
        // DELETE /api/encuestas/preguntas/1?usuarioId=1
        // =========================================
        app.MapDelete("/api/encuestas/preguntas/{preguntaId:int}",
            async Task<IResult> (
                int preguntaId,
                int usuarioId,
                ApplicationDbContext db) =>
        {
            if (!await EsRH(db, usuarioId))
                return Results.Forbid();

            var pregunta = await db.PreguntasEncuesta
                .FirstOrDefaultAsync(p => p.Id == preguntaId);

            if (pregunta == null)
                return Results.NotFound("Pregunta no encontrada.");

            var encuesta = await db.Encuestas
                .FirstOrDefaultAsync(e => e.Id == pregunta.EncuestaId);

            if (encuesta == null)
                return Results.NotFound("Encuesta no encontrada.");

            if (encuesta.Estado != "BORRADOR")
                return Results.BadRequest(
                    "No puedes eliminar preguntas después de publicar.");

            db.PreguntasEncuesta.Remove(pregunta);
            await db.SaveChangesAsync();

            return Results.Ok("Pregunta eliminada correctamente.");
        });

        // =========================================
        // PUBLICAR ENCUESTA
        // PUT /api/encuestas/1/publicar?usuarioId=1
        // =========================================
        app.MapPut("/api/encuestas/{id:int}/publicar",
            async Task<IResult> (
                int id,
                int usuarioId,
                ApplicationDbContext db) =>
        {
            if (!await EsRH(db, usuarioId))
                return Results.Forbid();

            var encuesta = await db.Encuestas
                .FirstOrDefaultAsync(e => e.Id == id);

            if (encuesta == null)
                return Results.NotFound("Encuesta no encontrada.");

            if (encuesta.Estado != "BORRADOR")
                return Results.BadRequest(
                    "Solo puedes publicar encuestas en BORRADOR.");

            var preguntas = await db.PreguntasEncuesta
                .Where(p => p.EncuestaId == id)
                .ToListAsync();

            if (preguntas.Count == 0)
                return Results.BadRequest(
                    "Agrega al menos una pregunta antes de publicar.");

            foreach (var pregunta in preguntas)
            {
                var totalOpciones = await db.OpcionesEncuesta
                    .CountAsync(o => o.PreguntaId == pregunta.Id);

                if (totalOpciones < 2)
                    return Results.BadRequest(
                        $"La pregunta '{pregunta.Texto}' necesita al menos dos opciones.");
            }

            encuesta.Estado = "PUBLICADA";
            encuesta.FechaPublicacion = FechaActual();

            await db.SaveChangesAsync();

            return Results.Ok("Encuesta publicada correctamente.");
        });

        // =========================================
        // CERRAR ENCUESTA
        // PUT /api/encuestas/1/cerrar?usuarioId=1
        // =========================================
        app.MapPut("/api/encuestas/{id:int}/cerrar",
            async Task<IResult> (
                int id,
                int usuarioId,
                ApplicationDbContext db) =>
        {
            if (!await EsRH(db, usuarioId))
                return Results.Forbid();

            var encuesta = await db.Encuestas
                .FirstOrDefaultAsync(e => e.Id == id);

            if (encuesta == null)
                return Results.NotFound("Encuesta no encontrada.");

            if (encuesta.Estado != "PUBLICADA")
                return Results.BadRequest(
                    "Solo puedes cerrar encuestas PUBLICADAS.");

            encuesta.Estado = "CERRADA";
            encuesta.FechaCierre = FechaActual();

            await db.SaveChangesAsync();

            return Results.Ok("Encuesta cerrada correctamente.");
        });
    }

    // =========================================
    // VERIFICAR QUE EL USUARIO SEA RH
    // =========================================
    private static async Task<bool> EsRH(
        ApplicationDbContext db,
        int usuarioId)
    {
        return await db.Usuarios.AnyAsync(u =>
            u.Id == usuarioId &&
            u.Activo &&
            u.rol == "RH");
    }

    // =========================================
    // LIMPIAR Y VALIDAR OPCIONES
    // =========================================
    private static List<string> LimpiarOpciones(List<string>? opciones)
    {
        return (opciones ?? new List<string>())
            .Where(o => !string.IsNullOrWhiteSpace(o))
            .Select(o => o.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static DateTime FechaActual()
    {
        return DateTime.SpecifyKind(
            DateTime.UtcNow,
            DateTimeKind.Unspecified);
    }
}

// =========================================
// DTOs / REQUESTS
// =========================================

public record CrearEncuestaRequest(
    string Titulo,
    string? Descripcion,
    int MinimoRespuestas = 5
);

public record EditarEncuestaRequest(
    string Titulo,
    string? Descripcion,
    int MinimoRespuestas
);

public record PreguntaEncuestaRequest(
    string Texto,
    bool Obligatoria,
    List<string> Opciones
);
