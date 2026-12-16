namespace ClinicaVeterinariaHuellas.Repositories.Common;

/// <summary>Normaliza fechas locales de Costa Rica (UTC-6) hacia UTC para almacenamiento TIMESTAMPTZ en PostgreSQL.</summary>
public static class CostaRicaTimeHelper
{
    private static readonly TimeZoneInfo CostaRicaTz = ResolveCostaRicaTimeZone();

    private static TimeZoneInfo ResolveCostaRicaTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Costa_Rica");
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Central America Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.CreateCustomTimeZone("CR", TimeSpan.FromHours(-6), "Costa Rica", "Costa Rica");
            }
        }
    }

    public static DateTimeOffset ToUtcDateTimeOffset(DateTime fechaHora)
    {
        return fechaHora.Kind switch
        {
            DateTimeKind.Utc => new DateTimeOffset(fechaHora, TimeSpan.Zero),
            DateTimeKind.Local => new DateTimeOffset(fechaHora.ToUniversalTime(), TimeSpan.Zero),
            _ => new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(fechaHora, DateTimeKind.Unspecified), CostaRicaTz),
                TimeSpan.Zero)
        };
    }

    public static DateTime ToCostaRicaLocal(DateTimeOffset utcOffset)
        => TimeZoneInfo.ConvertTime(utcOffset, CostaRicaTz).DateTime;
}
