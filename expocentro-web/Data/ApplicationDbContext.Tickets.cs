using Expocentro.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Expocentro.Web.Data;

/// <summary>
/// Modelo del módulo de tickets: áreas de servicio, sus categorías y
/// agentes, y los tickets con su conversación, historial y adjuntos.
/// </summary>
public partial class ApplicationDbContext
{
    private static void ConfigurarTickets(ModelBuilder modelBuilder)
    {
        // ============================
        // CATÁLOGOS
        // ============================

        modelBuilder.Entity<AreaServicio>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(100);
            e.Property(x => x.Prefijo).HasMaxLength(5);
            e.Property(x => x.Descripcion).HasMaxLength(300);
            e.Property(x => x.Icono).HasMaxLength(50);
            e.Property(x => x.CorreoNotificacion).HasMaxLength(150);

            e.HasIndex(x => x.Nombre).IsUnique();
            e.HasIndex(x => x.Prefijo).IsUnique();
        });

        modelBuilder.Entity<CategoriaTicket>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(100);
            e.Property(x => x.Descripcion).HasMaxLength(300);

            e.HasOne(x => x.AreaServicio)
                .WithMany(x => x.Categorias)
                .HasForeignKey(x => x.AreaServicioId)
                .OnDelete(DeleteBehavior.Restrict);

            // Sin categorías repetidas dentro de un área
            e.HasIndex(x => new { x.AreaServicioId, x.Nombre }).IsUnique();
        });

        modelBuilder.Entity<PrioridadTicket>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(30);
            e.HasIndex(x => x.Nombre).IsUnique();

            e.ToTable(t => t.HasCheckConstraint(
                "CK_PrioridadesTicket_HorasRespuesta", "\"HorasRespuesta\" > 0"));
        });

        modelBuilder.Entity<EstadoTicket>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(30);
            e.Property(x => x.Descripcion).HasMaxLength(300);
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        // ============================
        // AGENTES POR ÁREA
        // ============================

        modelBuilder.Entity<AgenteArea>(e =>
        {
            e.HasOne(x => x.AreaServicio)
                .WithMany(x => x.Agentes)
                .HasForeignKey(x => x.AreaServicioId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            // Un usuario es agente de un área una sola vez
            e.HasIndex(x => new { x.AreaServicioId, x.UsuarioId }).IsUnique();
        });

        // ============================
        // TICKETS
        // ============================

        modelBuilder.Entity<Ticket>(e =>
        {
            e.Property(x => x.Codigo).HasMaxLength(20);
            e.Property(x => x.Titulo).HasMaxLength(150);
            e.Property(x => x.Descripcion).HasMaxLength(4000);

            e.HasIndex(x => x.Codigo).IsUnique();

            // Catálogos y usuarios no se borran mientras tengan tickets
            e.HasOne(x => x.CategoriaTicket).WithMany()
                .HasForeignKey(x => x.CategoriaTicketId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.PrioridadTicket).WithMany()
                .HasForeignKey(x => x.PrioridadTicketId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.EstadoTicket).WithMany()
                .HasForeignKey(x => x.EstadoTicketId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.SolicitanteUsuario).WithMany()
                .HasForeignKey(x => x.SolicitanteUsuarioId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.AsignadoUsuario).WithMany()
                .HasForeignKey(x => x.AsignadoUsuarioId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Departamento).WithMany()
                .HasForeignKey(x => x.DepartamentoId).OnDelete(DeleteBehavior.Restrict);

            // El evento es opcional; si desapareciera, el ticket queda sin evento
            e.HasOne(x => x.SolicitudEvento)
                .WithMany(x => x.Tickets)
                .HasForeignKey(x => x.SolicitudEventoId)
                .OnDelete(DeleteBehavior.SetNull);

            e.ToTable(t => t.HasCheckConstraint(
                "CK_Tickets_FechaLimite", "\"FechaLimite\" > \"FechaCreacion\""));

            // Bandejas: por estado, por agente, por solicitante
            e.HasIndex(x => x.EstadoTicketId);
            e.HasIndex(x => x.AsignadoUsuarioId);
            e.HasIndex(x => x.SolicitanteUsuarioId);
        });

        modelBuilder.Entity<ComentarioTicket>(e =>
        {
            e.Property(x => x.Texto).HasMaxLength(4000);

            e.HasOne(x => x.Ticket)
                .WithMany(x => x.Comentarios)
                .HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Usuario).WithMany()
                .HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<HistorialEstadoTicket>(e =>
        {
            e.Property(x => x.Comentario).HasMaxLength(500);

            e.HasOne(x => x.Ticket)
                .WithMany(x => x.HistorialEstados)
                .HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.EstadoTicket).WithMany()
                .HasForeignKey(x => x.EstadoTicketId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Usuario).WithMany()
                .HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AdjuntoTicket>(e =>
        {
            e.Property(x => x.NombreArchivo).HasMaxLength(150);
            e.Property(x => x.TipoContenido).HasMaxLength(50);
            e.Property(x => x.HashSha256).HasMaxLength(64).IsFixedLength();

            e.ToTable(t => t.HasCheckConstraint(
                "CK_AdjuntosTicket_TamanoBytes",
                "\"TamanoBytes\" > 0 AND \"TamanoBytes\" <= 5242880"));

            e.HasOne(x => x.Ticket)
                .WithMany(x => x.Adjuntos)
                .HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.SubidoPorUsuario).WithMany()
                .HasForeignKey(x => x.SubidoPorUsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        // ============================
        // DATOS INICIALES
        // ============================

        modelBuilder.Entity<AreaServicio>().HasData(
            new AreaServicio
            {
                Id = 1, Nombre = "Tecnología de la Información", Prefijo = "TI", Icono = "bi-pc-display",
                Descripcion = "Equipos, impresoras, accesos, correo, red y aplicaciones."
            },
            new AreaServicio
            {
                Id = 2, Nombre = "Marketing", Prefijo = "MKT", Icono = "bi-megaphone",
                Descripcion = "Diseño, redes sociales, material impreso, fotografía y video."
            },
            new AreaServicio
            {
                Id = 3, Nombre = "Servicios Generales y Mantenimiento", Prefijo = "SG", Icono = "bi-tools",
                Descripcion = "Mantenimiento de instalaciones, limpieza, mobiliario y transporte."
            });

        var categorias = new (int Area, string Nombre)[]
        {
            (1, "Equipo de cómputo"), (1, "Impresoras"), (1, "Software y aplicaciones"),
            (1, "Accesos y contraseñas"), (1, "Correo y Microsoft 365"), (1, "Red e internet"),
            (1, "Soporte técnico para evento"), (1, "Otro"),

            (2, "Diseño gráfico"), (2, "Redes sociales"), (2, "Material impreso"),
            (2, "Fotografía y video"), (2, "Publicación en sitio web"), (2, "Comunicado interno"),
            (2, "Otro"),

            (3, "Electricidad"), (3, "Plomería"), (3, "Aire acondicionado"), (3, "Mobiliario"),
            (3, "Limpieza"), (3, "Transporte y mensajería"), (3, "Otro")
        };

        modelBuilder.Entity<CategoriaTicket>().HasData(
            categorias.Select((c, i) => new CategoriaTicket
            {
                Id = i + 1,
                AreaServicioId = c.Area,
                Nombre = c.Nombre
            }));

        modelBuilder.Entity<PrioridadTicket>().HasData(
            new PrioridadTicket { Id = 1, Nombre = "Baja", HorasRespuesta = 72, Orden = 1 },
            new PrioridadTicket { Id = 2, Nombre = "Media", HorasRespuesta = 24, Orden = 2 },
            new PrioridadTicket { Id = 3, Nombre = "Alta", HorasRespuesta = 8, Orden = 3 },
            new PrioridadTicket { Id = 4, Nombre = "Urgente", HorasRespuesta = 2, Orden = 4 });

        modelBuilder.Entity<EstadoTicket>().HasData(
            new EstadoTicket { Id = 1, Nombre = "Nuevo", Orden = 1, Descripcion = "Recibido, sin asignar." },
            new EstadoTicket { Id = 2, Nombre = "Asignado", Orden = 2, Descripcion = "Un agente del área lo tomó." },
            new EstadoTicket { Id = 3, Nombre = "En proceso", Orden = 3 },
            new EstadoTicket { Id = 4, Nombre = "En espera", Orden = 4, Descripcion = "Esperando información del solicitante o de un tercero." },
            new EstadoTicket { Id = 5, Nombre = "Resuelto", Orden = 5, Descripcion = "El agente lo resolvió; el solicitante puede confirmar o reabrir." },
            new EstadoTicket { Id = 6, Nombre = "Cerrado", Orden = 6, EsFinal = true },
            new EstadoTicket { Id = 7, Nombre = "Cancelado", Orden = 7, EsFinal = true });
    }
}
