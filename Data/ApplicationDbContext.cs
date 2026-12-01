
using Backend_custom_test.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend_custom_test.API.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // TABLAS EXISTENTES
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Empleado> Empleados { get; set; }
    public DbSet<HorarioEmpleado> HorariosEmpleados { get; set; }
    public DbSet<SolicitudVacaciones> SolicitudesVacaciones { get; set; }

    // TABLAS DE ENCUESTAS
    public DbSet<Encuesta> Encuestas { get; set; }
    public DbSet<PreguntaEncuesta> PreguntasEncuesta { get; set; }
    public DbSet<OpcionEncuesta> OpcionesEncuesta { get; set; }
    public DbSet<RespuestaEncuesta> RespuestasEncuesta { get; set; }
    public DbSet<EncuestaParticipacion> EncuestasParticipacion { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // USUARIOS
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("usuarios");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Id).HasColumnName("id");
            entity.Property(u => u.Nombre).HasColumnName("nombre");
            entity.Property(u => u.Correo).HasColumnName("correo");
            entity.Property(u => u.ContrasenaHash).HasColumnName("contrasena_hash");
            entity.Property(u => u.Activo).HasColumnName("activo");
            entity.Property(u => u.rol).HasColumnName("rol");
        });

        // EMPLEADOS
        modelBuilder.Entity<Empleado>(entity =>
        {
            entity.ToTable("empleados");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UsuarioId).HasColumnName("usuario_id");
            entity.Property(e => e.Nombre).HasColumnName("nombre");
            entity.Property(e => e.Apellido).HasColumnName("apellido");
            entity.Property(e => e.Telefono).HasColumnName("telefono");
            entity.Property(e => e.Puesto).HasColumnName("puesto");
            entity.Property(e => e.Departamento).HasColumnName("departamento");
            entity.Property(e => e.FechaIngreso).HasColumnName("fecha_ingreso");
            entity.Property(e => e.Activo).HasColumnName("activo");
        });

        // HORARIOS
        modelBuilder.Entity<HorarioEmpleado>(entity =>
        {
            entity.ToTable("horarios_empleados");
            entity.HasKey(h => h.Id);

            entity.Property(h => h.Id).HasColumnName("id");
            entity.Property(h => h.EmpleadoId).HasColumnName("empleado_id");
            entity.Property(h => h.DiaDescanso).HasColumnName("dia_descanso");
            entity.Property(h => h.PrimeraGuardia)
                .HasColumnName("primera_guardia")
                .HasColumnType("date");

            entity.HasOne<Empleado>()
                .WithOne()
                .HasForeignKey<HorarioEmpleado>(h => h.EmpleadoId);
        });

        // VACACIONES
        modelBuilder.Entity<SolicitudVacaciones>(entity =>
        {
            entity.ToTable("solicitudes_vacaciones");
            entity.HasKey(v => v.Id);

            entity.Property(v => v.Id).HasColumnName("id");
            entity.Property(v => v.EmpleadoId).HasColumnName("empleado_id");
            entity.Property(v => v.FechaInicio)
                .HasColumnName("fecha_inicio")
                .HasColumnType("date");
            entity.Property(v => v.FechaFin)
                .HasColumnName("fecha_fin")
                .HasColumnType("date");
            entity.Property(v => v.Estado).HasColumnName("estado");
            entity.Property(v => v.FechaSolicitud)
                .HasColumnName("fecha_solicitud")
                .HasColumnType("timestamp without time zone");
            entity.Property(v => v.FechaRespuesta)
                .HasColumnName("fecha_respuesta")
                .HasColumnType("timestamp without time zone");

            entity.HasOne<Empleado>()
                .WithMany()
                .HasForeignKey(v => v.EmpleadoId);
        });

        // ENCUESTAS
        modelBuilder.Entity<Encuesta>(entity =>
        {
            entity.ToTable("encuestas");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Titulo).HasColumnName("titulo");
            entity.Property(e => e.Descripcion).HasColumnName("descripcion");
            entity.Property(e => e.Estado).HasColumnName("estado");
            entity.Property(e => e.MinimoRespuestas).HasColumnName("minimo_respuestas");
            entity.Property(e => e.FechaCreacion)
                .HasColumnName("fecha_creacion")
                .HasColumnType("timestamp without time zone");
            entity.Property(e => e.FechaPublicacion)
                .HasColumnName("fecha_publicacion")
                .HasColumnType("timestamp without time zone");
            entity.Property(e => e.FechaCierre)
                .HasColumnName("fecha_cierre")
                .HasColumnType("timestamp without time zone");
        });

        // PREGUNTAS
        modelBuilder.Entity<PreguntaEncuesta>(entity =>
        {
            entity.ToTable("preguntas_encuesta");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.EncuestaId).HasColumnName("encuesta_id");
            entity.Property(p => p.Texto).HasColumnName("texto");
            entity.Property(p => p.Orden).HasColumnName("orden");
            entity.Property(p => p.Obligatoria).HasColumnName("obligatoria");

            entity.HasOne<Encuesta>()
                .WithMany()
                .HasForeignKey(p => p.EncuestaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // OPCIONES
        modelBuilder.Entity<OpcionEncuesta>(entity =>
        {
            entity.ToTable("opciones_encuesta");
            entity.HasKey(o => o.Id);

            entity.Property(o => o.Id).HasColumnName("id");
            entity.Property(o => o.PreguntaId).HasColumnName("pregunta_id");
            entity.Property(o => o.Texto).HasColumnName("texto");
            entity.Property(o => o.Orden).HasColumnName("orden");

            entity.HasOne<PreguntaEncuesta>()
                .WithMany()
                .HasForeignKey(o => o.PreguntaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // RESPUESTAS ANÓNIMAS
        modelBuilder.Entity<RespuestaEncuesta>(entity =>
        {
            entity.ToTable("respuestas_encuesta");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Id).HasColumnName("id");
            entity.Property(r => r.EncuestaId).HasColumnName("encuesta_id");
            entity.Property(r => r.PreguntaId).HasColumnName("pregunta_id");
            entity.Property(r => r.OpcionId).HasColumnName("opcion_id");
            entity.Property(r => r.FechaRespuesta)
                .HasColumnName("fecha_respuesta")
                .HasColumnType("timestamp without time zone");

            entity.HasOne<Encuesta>()
                .WithMany()
                .HasForeignKey(r => r.EncuestaId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<PreguntaEncuesta>()
                .WithMany()
                .HasForeignKey(r => r.PreguntaId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<OpcionEncuesta>()
                .WithMany()
                .HasForeignKey(r => r.OpcionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // CONTROL DE PARTICIPACIÓN
        modelBuilder.Entity<EncuestaParticipacion>(entity =>
        {
            entity.ToTable("encuestas_participacion");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.EncuestaId).HasColumnName("encuesta_id");
            entity.Property(p => p.UsuarioId).HasColumnName("usuario_id");
            entity.Property(p => p.FechaParticipacion)
                .HasColumnName("fecha_participacion")
                .HasColumnType("timestamp without time zone");

            entity.HasIndex(p => new { p.EncuestaId, p.UsuarioId })
                .IsUnique();

            entity.HasOne<Encuesta>()
                .WithMany()
                .HasForeignKey(p => p.EncuestaId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(p => p.UsuarioId);
        });
    }
}
