namespace ClinicaVeterinariaHuellas.Models;

/// <summary>Personal autorizado de la clínica veterinaria.</summary>
public class Usuario
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Identificacion { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public string? GoogleSubject { get; set; }

    public ICollection<Cita> CitasAtendidas { get; set; } = [];
    public ICollection<ExpedienteClinico> ExpedientesRegistrados { get; set; } = [];
}

/// <summary>Propietario responsable de uno o más pacientes.</summary>
public class Propietario
{
    public int Id { get; set; }
    public string Identificacion { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string? Correo { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;

    public ICollection<Paciente> Pacientes { get; set; } = [];
}

/// <summary>Mascota atendida en la clínica.</summary>
public class Paciente
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public int PropietarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Especie { get; set; } = string.Empty;
    public string Raza { get; set; } = string.Empty;
    public string Sexo { get; set; } = string.Empty;
    public decimal PesoKg { get; set; }
    public string FichaExtra { get; set; } = "{}";
    public bool Activo { get; set; } = true;

    public Propietario? Propietario { get; set; }
    public ICollection<Cita> Citas { get; set; } = [];
    public ICollection<ExpedienteClinico> Expedientes { get; set; } = [];
}

/// <summary>Cita programada, atendida o cancelada.</summary>
public class Cita
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public int PacienteId { get; set; }
    public int VeterinarioId { get; set; }
    public DateTimeOffset FechaHora { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string Estado { get; set; } = "PROGRAMADA";
    public DateTimeOffset CreadaEn { get; set; }

    public Paciente? Paciente { get; set; }
    public Usuario? Veterinario { get; set; }
    public ExpedienteClinico? ExpedienteClinico { get; set; }
}

/// <summary>Expediente clínico asociado de forma única a una cita.</summary>
public class ExpedienteClinico
{
    public int Id { get; set; }
    public int CitaId { get; set; }
    public int PacienteId { get; set; }
    public int VeterinarioId { get; set; }
    public string Diagnostico { get; set; } = string.Empty;
    public string Tratamiento { get; set; } = string.Empty;
    public string SignosVitales { get; set; } = "{}";
    public bool Cerrado { get; set; }
    public DateTimeOffset RegistradoEn { get; set; }

    public Cita? Cita { get; set; }
    public Paciente? Paciente { get; set; }
    public Usuario? Veterinario { get; set; }
}

/// <summary>Bitácora inmutable de auditoría de eventos.</summary>
public class AuditoriaEvento
{
    public long Id { get; set; }
    public string TablaAfectada { get; set; } = string.Empty;
    public string Operacion { get; set; } = string.Empty;
    public int RegistroId { get; set; }
    public string Detalle { get; set; } = string.Empty;
    public DateTimeOffset EjecutadoEn { get; set; }
}

/// <summary>Proyección de lectura de la vista vw_agenda_citas.</summary>
public class AgendaCitaVista
{
    public int CitaId { get; set; }
    public string CitaCodigo { get; set; } = string.Empty;
    public DateTimeOffset FechaHora { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string EstadoLegible { get; set; } = string.Empty;
    public DateTimeOffset CreadaEn { get; set; }
    public int PacienteId { get; set; }
    public string PacienteCodigo { get; set; } = string.Empty;
    public string PacienteNombre { get; set; } = string.Empty;
    public string PacienteEspecie { get; set; } = string.Empty;
    public string PacienteRaza { get; set; } = string.Empty;
    public int PropietarioId { get; set; }
    public string PropietarioIdentificacion { get; set; } = string.Empty;
    public string PropietarioNombre { get; set; } = string.Empty;
    public string PropietarioTelefono { get; set; } = string.Empty;
    public int VeterinarioId { get; set; }
    public string VeterinarioCodigo { get; set; } = string.Empty;
    public string VeterinarioNombre { get; set; } = string.Empty;
    public string VeterinarioCorreo { get; set; } = string.Empty;
}

/// <summary>Proyección de lectura de la vista vw_historial_expedientes.</summary>
public class HistorialExpedienteVista
{
    public int ExpedienteId { get; set; }
    public DateTimeOffset RegistradoEn { get; set; }
    public string Diagnostico { get; set; } = string.Empty;
    public string Tratamiento { get; set; } = string.Empty;
    public string SignosVitales { get; set; } = "{}";
    public bool Cerrado { get; set; }
    public string EstadoExpediente { get; set; } = string.Empty;
    public int CitaId { get; set; }
    public string CitaCodigo { get; set; } = string.Empty;
    public DateTimeOffset CitaFechaHora { get; set; }
    public string CitaMotivo { get; set; } = string.Empty;
    public int PacienteId { get; set; }
    public string PacienteCodigo { get; set; } = string.Empty;
    public string PacienteNombre { get; set; } = string.Empty;
    public string PacienteEspecie { get; set; } = string.Empty;
    public string PacienteRaza { get; set; } = string.Empty;
    public int PropietarioId { get; set; }
    public string PropietarioIdentificacion { get; set; } = string.Empty;
    public string PropietarioNombre { get; set; } = string.Empty;
    public string PropietarioTelefono { get; set; } = string.Empty;
    public int VeterinarioId { get; set; }
    public string VeterinarioCodigo { get; set; } = string.Empty;
    public string VeterinarioNombre { get; set; } = string.Empty;
}
