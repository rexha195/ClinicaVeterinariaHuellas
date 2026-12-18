namespace ClinicaVeterinariaHuellas.Models;

public class ReportesDataDto
{
    public int TotalPacientesActivos { get; set; }
    public int CitasProgramadasHoy { get; set; }
    public int TotalCitas { get; set; }
    public int TotalCitasAtendidas { get; set; }
    public int TotalExpedientesCerrados { get; set; }
    public List<ReportePuntoDto> CitasPorEstado { get; set; } = [];
    public List<ReportePuntoDto> CitasPorVeterinario { get; set; } = [];
    public List<ReportePuntoDto> PacientesPorEspecie { get; set; } = [];
    public List<ReportePuntoDto> AtencionesPorFecha { get; set; } = [];
}

public class ReportePuntoDto
{
    public string Categoria { get; set; } = string.Empty;
    public long Total { get; set; }
}
