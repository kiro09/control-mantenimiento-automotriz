using SQLite;

namespace ControlMantenimientoAutomotriz.Models;

public class UserAccount
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string IdentificacionPersonal { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool CuentaSuspendida { get; set; }
    public string FrecuenciaRespaldo { get; set; } = "24h";
    public DateTime? UltimoRespaldo { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    [Ignore]
    public string PrimerNombre =>
        NombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Usuario";

    [Ignore]
    public string Iniciales
    {
        get
        {
            var parts = NombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "U";
            if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
            return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
        }
    }
}

public class Vehicle
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int CatalogoId { get; set; }
    public string Marca { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public int Año { get; set; }
    public string Vin { get; set; } = string.Empty;
    public double KilometrajeActual { get; set; }
    public double ConsumoIdealKmL { get; set; } = 15.0;
    public double CapacidadTanqueLitros { get; set; } = 45.0;
    public bool EsVehiculoActivo { get; set; } = true;
    public string FrecuenciaCalibracion { get; set; } = "1m";
    public DateTime ProximaCalibracion { get; set; } = DateTime.Today.AddMonths(1);

    [Ignore]
    public string NombreCompleto => $"{Marca} {Modelo} {Año}".Trim();
}

public class MaintenanceRecord
{
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();
    public int VehicleId { get; set; }
    public string Tipo { get; set; } = string.Empty; // Pieza o fluido: Bujías, Aceite de motor, Anticongelante...
    public string Categoria { get; set; } = "Pieza"; // Pieza | Fluido | Gasolina
    public DateTime Fecha { get; set; } = DateTime.Today;
    public double Kilometraje { get; set; }
    public decimal Costo { get; set; }
    public string Taller { get; set; } = string.Empty;
}

public class FuelLoad
{
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();
    public int VehicleId { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Now;
    public double Litros { get; set; }
    public string NivelAntes { get; set; } = string.Empty;
    public string NivelDespues { get; set; } = string.Empty;
    public double Kilometraje { get; set; }
    public double KmPorLitro { get; set; }
}

public class PartStatus
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = "Pieza"; // Pieza | Fluido
    public double PorcentajeVidaUtil { get; set; } // 0-100
    public double KmRestantes { get; set; }
    public double KmVidaUtilIdeal { get; set; }
    public DateTime? UltimoCambio { get; set; }
    public double KmUltimoCambio { get; set; }
    public bool ConsumoAnormal { get; set; }

    [Ignore]
    public double Progreso => Math.Clamp(PorcentajeVidaUtil / 100.0, 0, 1);

    [Ignore]
    public string ColorHex => ConsumoAnormal || PorcentajeVidaUtil < 20
        ? "#E5484D"
        : PorcentajeVidaUtil < 50
            ? "#F5A623"
            : "#1B9E6B";
}

public class AlertItem
{
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();
    public int VehicleId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Nivel { get; set; } = "Info"; // Alerta | Advertencia | Info
    public DateTime Fecha { get; set; } = DateTime.Now;
    public bool Leida { get; set; }

    [Ignore]
    public string ColorHex => Nivel == "Alerta"
        ? "#E5484D"
        : Nivel == "Advertencia"
            ? "#F5A623"
            : "#1B9E6B";
}

public class RoutePoint
{
    public double Lat { get; set; }
    public double Lon { get; set; }
    public DateTime Timestamp { get; set; }
}

public class TripRecord
{
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();
    public int VehicleId { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Today;
    public double Km { get; set; }
    public int DuracionMin { get; set; }
    public bool GpsActivo { get; set; } = true;
    public string RutaJson { get; set; } = string.Empty;
}

public sealed class VehicleCatalogEntry
{
    public int Id { get; init; }
    public string Marca { get; init; } = string.Empty;
    public string Modelo { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public int AnioInicio { get; init; }
    public int AnioFin { get; init; }
    public double ConsumoGasolinaIdealKmL { get; init; }
    public double CapacidadTanqueLitros { get; init; }
    public int VidaUtilAceiteKm { get; init; }
    public int VidaUtilBujiasKm { get; init; }
    public int VidaUtilAnticongelanteKm { get; init; }
    public int VidaUtilFrenosKm { get; init; }
    public int VidaUtilFiltrosKm { get; init; }
}
