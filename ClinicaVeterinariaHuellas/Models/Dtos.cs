using System.ComponentModel.DataAnnotations;

namespace ClinicaVeterinariaHuellas.Models;

// -----------------------------------------------------------------------------
// Usuarios
// -----------------------------------------------------------------------------
public class UsuarioDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Identificacion { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class UsuarioFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(20, ErrorMessage = "El código no puede exceder 20 caracteres.")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La identificación es obligatoria.")]
    [StringLength(30, ErrorMessage = "La identificación no puede exceder 30 caracteres.")]
    public string Identificacion { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(120, ErrorMessage = "El nombre no puede exceder 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(150)]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El rol es obligatorio.")]
    [RegularExpression("^(ADMINISTRADOR|VETERINARIO|RECEPCION|READONLY)$", ErrorMessage = "El rol debe ser ADMINISTRADOR, VETERINARIO, RECEPCION o READONLY.")]
    public string Rol { get; set; } = "VETERINARIO";

    public bool Activo { get; set; } = true;
}

// -----------------------------------------------------------------------------
// Propietarios
// -----------------------------------------------------------------------------
public class PropietarioDto
{
    public int Id { get; set; }
    public string Identificacion { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string? Correo { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class PropietarioFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "La identificación es obligatoria.")]
    [StringLength(30, ErrorMessage = "La identificación no puede exceder 30 caracteres.")]
    public string Identificacion { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(120, ErrorMessage = "El nombre no puede exceder 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [StringLength(25, ErrorMessage = "El teléfono no puede exceder 25 caracteres.")]
    public string Telefono { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(150)]
    public string? Correo { get; set; }

    [Required(ErrorMessage = "La dirección es obligatoria.")]
    [StringLength(250, ErrorMessage = "La dirección no puede exceder 250 caracteres.")]
    public string Direccion { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;
}

// -----------------------------------------------------------------------------
// Pacientes
// -----------------------------------------------------------------------------
public class PacienteDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public int PropietarioId { get; set; }
    public string PropietarioNombre { get; set; } = string.Empty;
    public string PropietarioIdentificacion { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Especie { get; set; } = string.Empty;
    public string Raza { get; set; } = string.Empty;
    public string Sexo { get; set; } = string.Empty;
    public decimal PesoKg { get; set; }
    public string FichaExtra { get; set; } = "{}";
    public bool Activo { get; set; }
}

public class PacienteFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(20, ErrorMessage = "El código no puede exceder 20 caracteres.")]
    public string Codigo { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un propietario.")]
    public int PropietarioId { get; set; }

    [Required(ErrorMessage = "El nombre de la mascota es obligatorio.")]
    [StringLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La especie es obligatoria.")]
    [StringLength(50)]
    public string Especie { get; set; } = string.Empty;

    [Required(ErrorMessage = "La raza es obligatoria.")]
    [StringLength(80)]
    public string Raza { get; set; } = string.Empty;

    [Required(ErrorMessage = "El sexo es obligatorio.")]
    [RegularExpression("^(MACHO|HEMBRA)$", ErrorMessage = "El sexo debe ser MACHO o HEMBRA.")]
    public string Sexo { get; set; } = "MACHO";

    [Range(0.01, 999.99, ErrorMessage = "El peso debe ser mayor a 0 kg.")]
    public decimal PesoKg { get; set; } = 1.00m;

    [Required(ErrorMessage = "La ficha extra JSON es obligatoria.")]
    public string FichaExtra { get; set; } = "{\n  \"vacunas\": [],\n  \"alergias\": \"Ninguna\",\n  \"color\": \"\"\n}";

    public bool Activo { get; set; } = true;
}

// -----------------------------------------------------------------------------
// Citas
// -----------------------------------------------------------------------------
public class CitaCreateModel
{
    [Required(ErrorMessage = "El código de cita es obligatorio.")]
    [StringLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un paciente.")]
    public int PacienteId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un veterinario.")]
    public int VeterinarioId { get; set; }

    [Required(ErrorMessage = "La fecha y hora son obligatorias.")]
    public DateTime FechaHora { get; set; } = DateTime.Now.Date.AddDays(1).AddHours(9);

    [Required(ErrorMessage = "El motivo de consulta es obligatorio.")]
    [StringLength(250)]
    public string Motivo { get; set; } = string.Empty;
}

public class CitaUpdateModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un paciente.")]
    public int PacienteId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un veterinario.")]
    public int VeterinarioId { get; set; }

    [Required(ErrorMessage = "La fecha y hora son obligatorias.")]
    public DateTime FechaHora { get; set; }

    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [StringLength(250)]
    public string Motivo { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(PROGRAMADA|ATENDIDA|CANCELADA)$", ErrorMessage = "Estado inválido.")]
    public string Estado { get; set; } = "PROGRAMADA";
}

public class CitaEstadoRequest
{
    [Required]
    [RegularExpression("^(PROGRAMADA|ATENDIDA|CANCELADA)$", ErrorMessage = "Estado inválido.")]
    public string Estado { get; set; } = string.Empty;
}

// -----------------------------------------------------------------------------
// Expedientes Clínicos
// -----------------------------------------------------------------------------
public class ExpedienteFormModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una cita.")]
    public int CitaId { get; set; }

    [Range(1, int.MaxValue)]
    public int PacienteId { get; set; }

    [Range(1, int.MaxValue)]
    public int VeterinarioId { get; set; }

    [Required(ErrorMessage = "El diagnóstico es obligatorio.")]
    public string Diagnostico { get; set; } = string.Empty;

    [Required(ErrorMessage = "El tratamiento es obligatorio.")]
    public string Tratamiento { get; set; } = string.Empty;

    [Required(ErrorMessage = "Los signos vitales JSON son obligatorios.")]
    public string SignosVitales { get; set; } = "{\n  \"temperatura_c\": 38.5,\n  \"frecuencia_cardiaca_lpm\": 90,\n  \"frecuencia_respiratoria_rpm\": 22\n}";

    public bool Cerrado { get; set; }
}

// -----------------------------------------------------------------------------
// Dashboard
// -----------------------------------------------------------------------------
public class DashboardSummaryDto
{
    public int TotalPropietariosActivos { get; set; }
    public int TotalPacientesActivos { get; set; }
    public int TotalCitasProgramadas { get; set; }
    public int TotalExpedientesClinicos { get; set; }
    public int TotalEventosAuditoria { get; set; }
    public List<AgendaCitaVista> ProximasCitas { get; set; } = [];
    public List<AuditoriaEvento> UltimosEventos { get; set; } = [];
}
