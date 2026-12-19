using ClinicaVeterinariaHuellas.Models;
using Microsoft.EntityFrameworkCore;

namespace ClinicaVeterinariaHuellas.Data;

/// <summary>Contexto Entity Framework Core para la base PostgreSQL clinica_veterinaria_huellas.</summary>
public class HuellasDbContext(DbContextOptions<HuellasDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Propietario> Propietarios => Set<Propietario>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<ExpedienteClinico> ExpedientesClinicos => Set<ExpedienteClinico>();
    public DbSet<AuditoriaEvento> AuditoriaEventos => Set<AuditoriaEvento>();

    public DbSet<AgendaCitaVista> AgendaCitasVista => Set<AgendaCitaVista>();
    public DbSet<HistorialExpedienteVista> HistorialExpedientesVista => Set<HistorialExpedienteVista>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("usuarios");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            entity.Property(e => e.Codigo).HasColumnName("codigo").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Identificacion).HasColumnName("identificacion").HasMaxLength(30).IsRequired();
            entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(120).IsRequired();
            entity.Property(e => e.Correo).HasColumnName("correo").HasMaxLength(150).IsRequired();
            entity.Property(e => e.Rol).HasColumnName("rol").HasMaxLength(20).IsRequired();
            entity.Property(e => e.Activo).HasColumnName("activo").HasDefaultValue(true);
            entity.Property(e => e.GoogleSubject).HasColumnName("google_subject").HasMaxLength(255);

            entity.HasIndex(e => e.Codigo).IsUnique();
            entity.HasIndex(e => e.Identificacion).IsUnique();
            entity.HasIndex(e => e.Correo).IsUnique();
            entity.HasIndex(e => e.GoogleSubject).IsUnique().HasFilter("google_subject IS NOT NULL");
        });

        modelBuilder.Entity<Propietario>(entity =>
        {
            entity.ToTable("propietarios");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            entity.Property(e => e.Identificacion).HasColumnName("identificacion").HasMaxLength(30).IsRequired();
            entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(120).IsRequired();
            entity.Property(e => e.Telefono).HasColumnName("telefono").HasMaxLength(25).IsRequired();
            entity.Property(e => e.Correo).HasColumnName("correo").HasMaxLength(150);
            entity.Property(e => e.Direccion).HasColumnName("direccion").HasMaxLength(250).IsRequired();
            entity.Property(e => e.Activo).HasColumnName("activo").HasDefaultValue(true);

            entity.HasIndex(e => e.Identificacion).IsUnique();
        });

        modelBuilder.Entity<Paciente>(entity =>
        {
            entity.ToTable("pacientes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            entity.Property(e => e.Codigo).HasColumnName("codigo").HasMaxLength(20).IsRequired();
            entity.Property(e => e.PropietarioId).HasColumnName("propietario_id").IsRequired();
            entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(80).IsRequired();
            entity.Property(e => e.Especie).HasColumnName("especie").HasMaxLength(50).IsRequired();
            entity.Property(e => e.Raza).HasColumnName("raza").HasMaxLength(80).IsRequired();
            entity.Property(e => e.Sexo).HasColumnName("sexo").HasMaxLength(15).IsRequired();
            entity.Property(e => e.PesoKg).HasColumnName("peso_kg").HasPrecision(6, 2).IsRequired();
            entity.Property(e => e.FichaExtra).HasColumnName("ficha_extra").HasColumnType("jsonb").HasDefaultValue("{}").IsRequired();
            entity.Property(e => e.Activo).HasColumnName("activo").HasDefaultValue(true);

            entity.HasIndex(e => e.Codigo).IsUnique();
            entity.HasOne(e => e.Propietario)
                .WithMany(p => p.Pacientes)
                .HasForeignKey(e => e.PropietarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Cita>(entity =>
        {
            entity.ToTable("citas");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            entity.Property(e => e.Codigo).HasColumnName("codigo").HasMaxLength(20).IsRequired();
            entity.Property(e => e.PacienteId).HasColumnName("paciente_id").IsRequired();
            entity.Property(e => e.VeterinarioId).HasColumnName("veterinario_id").IsRequired();
            entity.Property(e => e.FechaHora).HasColumnName("fecha_hora").IsRequired();
            entity.Property(e => e.Motivo).HasColumnName("motivo").HasMaxLength(250).IsRequired();
            entity.Property(e => e.Estado).HasColumnName("estado").HasMaxLength(20).HasDefaultValue("PROGRAMADA").IsRequired();
            entity.Property(e => e.CreadaEn).HasColumnName("creada_en").HasDefaultValueSql("NOW()");

            entity.HasIndex(e => e.Codigo).IsUnique();
            entity.HasOne(e => e.Paciente)
                .WithMany(p => p.Citas)
                .HasForeignKey(e => e.PacienteId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Veterinario)
                .WithMany(u => u.CitasAtendidas)
                .HasForeignKey(e => e.VeterinarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExpedienteClinico>(entity =>
        {
            entity.ToTable("expedientes_clinicos");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            entity.Property(e => e.CitaId).HasColumnName("cita_id").IsRequired();
            entity.Property(e => e.PacienteId).HasColumnName("paciente_id").IsRequired();
            entity.Property(e => e.VeterinarioId).HasColumnName("veterinario_id").IsRequired();
            entity.Property(e => e.Diagnostico).HasColumnName("diagnostico").IsRequired();
            entity.Property(e => e.Tratamiento).HasColumnName("tratamiento").IsRequired();
            entity.Property(e => e.SignosVitales).HasColumnName("signos_vitales").HasColumnType("jsonb").HasDefaultValue("{}").IsRequired();
            entity.Property(e => e.Cerrado).HasColumnName("cerrado").HasDefaultValue(false);
            entity.Property(e => e.RegistradoEn).HasColumnName("registrado_en").HasDefaultValueSql("NOW()");

            entity.HasIndex(e => e.CitaId).IsUnique();
            entity.HasOne(e => e.Cita)
                .WithOne(c => c.ExpedienteClinico)
                .HasForeignKey<ExpedienteClinico>(e => e.CitaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Paciente)
                .WithMany(p => p.Expedientes)
                .HasForeignKey(e => e.PacienteId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Veterinario)
                .WithMany(u => u.ExpedientesRegistrados)
                .HasForeignKey(e => e.VeterinarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditoriaEvento>(entity =>
        {
            entity.ToTable("auditoria_eventos");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            entity.Property(e => e.TablaAfectada).HasColumnName("tabla_afectada").HasMaxLength(60).IsRequired();
            entity.Property(e => e.Operacion).HasColumnName("operacion").HasMaxLength(20).IsRequired();
            entity.Property(e => e.RegistroId).HasColumnName("registro_id").IsRequired();
            entity.Property(e => e.Detalle).HasColumnName("detalle").IsRequired();
            entity.Property(e => e.EjecutadoEn).HasColumnName("ejecutado_en").HasDefaultValueSql("NOW()");
        });

        modelBuilder.Entity<AgendaCitaVista>(entity =>
        {
            entity.HasNoKey().ToView("vw_agenda_citas");
            entity.Property(e => e.CitaId).HasColumnName("cita_id");
            entity.Property(e => e.CitaCodigo).HasColumnName("cita_codigo");
            entity.Property(e => e.FechaHora).HasColumnName("fecha_hora");
            entity.Property(e => e.Motivo).HasColumnName("motivo");
            entity.Property(e => e.Estado).HasColumnName("estado");
            entity.Property(e => e.EstadoLegible).HasColumnName("estado_legible");
            entity.Property(e => e.CreadaEn).HasColumnName("creada_en");
            entity.Property(e => e.PacienteId).HasColumnName("paciente_id");
            entity.Property(e => e.PacienteCodigo).HasColumnName("paciente_codigo");
            entity.Property(e => e.PacienteNombre).HasColumnName("paciente_nombre");
            entity.Property(e => e.PacienteEspecie).HasColumnName("paciente_especie");
            entity.Property(e => e.PacienteRaza).HasColumnName("paciente_raza");
            entity.Property(e => e.PropietarioId).HasColumnName("propietario_id");
            entity.Property(e => e.PropietarioIdentificacion).HasColumnName("propietario_identificacion");
            entity.Property(e => e.PropietarioNombre).HasColumnName("propietario_nombre");
            entity.Property(e => e.PropietarioTelefono).HasColumnName("propietario_telefono");
            entity.Property(e => e.VeterinarioId).HasColumnName("veterinario_id");
            entity.Property(e => e.VeterinarioCodigo).HasColumnName("veterinario_codigo");
            entity.Property(e => e.VeterinarioNombre).HasColumnName("veterinario_nombre");
            entity.Property(e => e.VeterinarioCorreo).HasColumnName("veterinario_correo");
        });

        modelBuilder.Entity<HistorialExpedienteVista>(entity =>
        {
            entity.HasNoKey().ToView("vw_historial_expedientes");
            entity.Property(e => e.ExpedienteId).HasColumnName("expediente_id");
            entity.Property(e => e.RegistradoEn).HasColumnName("registrado_en");
            entity.Property(e => e.Diagnostico).HasColumnName("diagnostico");
            entity.Property(e => e.Tratamiento).HasColumnName("tratamiento");
            entity.Property(e => e.SignosVitales).HasColumnName("signos_vitales");
            entity.Property(e => e.Cerrado).HasColumnName("cerrado");
            entity.Property(e => e.EstadoExpediente).HasColumnName("estado_expediente");
            entity.Property(e => e.CitaId).HasColumnName("cita_id");
            entity.Property(e => e.CitaCodigo).HasColumnName("cita_codigo");
            entity.Property(e => e.CitaFechaHora).HasColumnName("cita_fecha_hora");
            entity.Property(e => e.CitaMotivo).HasColumnName("cita_motivo");
            entity.Property(e => e.PacienteId).HasColumnName("paciente_id");
            entity.Property(e => e.PacienteCodigo).HasColumnName("paciente_codigo");
            entity.Property(e => e.PacienteNombre).HasColumnName("paciente_nombre");
            entity.Property(e => e.PacienteEspecie).HasColumnName("paciente_especie");
            entity.Property(e => e.PacienteRaza).HasColumnName("paciente_raza");
            entity.Property(e => e.PropietarioId).HasColumnName("propietario_id");
            entity.Property(e => e.PropietarioIdentificacion).HasColumnName("propietario_identificacion");
            entity.Property(e => e.PropietarioNombre).HasColumnName("propietario_nombre");
            entity.Property(e => e.PropietarioTelefono).HasColumnName("propietario_telefono");
            entity.Property(e => e.VeterinarioId).HasColumnName("veterinario_id");
            entity.Property(e => e.VeterinarioCodigo).HasColumnName("veterinario_codigo");
            entity.Property(e => e.VeterinarioNombre).HasColumnName("veterinario_nombre");
        });
    }
}
