using ControlMantenimientoAutomotriz.Models;

namespace ControlMantenimientoAutomotriz.Services;

/// <summary>
/// Catálogo oficial de vehículos (16 modelos de 8 marcas líderes en México)
/// y catálogo de piezas/fluidos para registro de mantenimientos.
/// </summary>
public static class VehicleCatalog
{
    public static readonly IReadOnlyList<VehicleCatalogEntry> Entries = new List<VehicleCatalogEntry>
    {
        new() { Id = 1, Marca = "Nissan", Modelo = "Versa", Tipo = "Sedán", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 15.0, CapacidadTanqueLitros = 41, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 30000, VidaUtilAnticongelanteKm = 40000, VidaUtilFrenosKm = 35000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 2, Marca = "Nissan", Modelo = "Kicks", Tipo = "Camioneta (SUV)", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 14.2, CapacidadTanqueLitros = 41, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 30000, VidaUtilAnticongelanteKm = 40000, VidaUtilFrenosKm = 35000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 3, Marca = "Chevrolet", Modelo = "Aveo", Tipo = "Sedán", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 14.8, CapacidadTanqueLitros = 45, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 25000, VidaUtilAnticongelanteKm = 40000, VidaUtilFrenosKm = 30000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 4, Marca = "Chevrolet", Modelo = "Tracker", Tipo = "Camioneta (SUV)", AnioInicio = 2021, AnioFin = 2026, ConsumoGasolinaIdealKmL = 13.8, CapacidadTanqueLitros = 44, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 30000, VidaUtilAnticongelanteKm = 40000, VidaUtilFrenosKm = 35000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 5, Marca = "Volkswagen", Modelo = "Jetta", Tipo = "Sedán", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 14.5, CapacidadTanqueLitros = 50, VidaUtilAceiteKm = 15000, VidaUtilBujiasKm = 40000, VidaUtilAnticongelanteKm = 50000, VidaUtilFrenosKm = 35000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 6, Marca = "Volkswagen", Modelo = "Taos", Tipo = "Camioneta (SUV)", AnioInicio = 2021, AnioFin = 2026, ConsumoGasolinaIdealKmL = 13.5, CapacidadTanqueLitros = 50, VidaUtilAceiteKm = 15000, VidaUtilBujiasKm = 40000, VidaUtilAnticongelanteKm = 50000, VidaUtilFrenosKm = 35000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 7, Marca = "Toyota", Modelo = "Corolla", Tipo = "Sedán", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 16.5, CapacidadTanqueLitros = 50, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 45000, VidaUtilAnticongelanteKm = 50000, VidaUtilFrenosKm = 40000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 8, Marca = "Toyota", Modelo = "RAV4", Tipo = "Camioneta (SUV)", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 13.2, CapacidadTanqueLitros = 55, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 45000, VidaUtilAnticongelanteKm = 50000, VidaUtilFrenosKm = 40000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 9, Marca = "Kia", Modelo = "K3 (antes Rio)", Tipo = "Sedán", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 15.2, CapacidadTanqueLitros = 45, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 30000, VidaUtilAnticongelanteKm = 40000, VidaUtilFrenosKm = 35000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 10, Marca = "Kia", Modelo = "Seltos", Tipo = "Camioneta (SUV)", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 13.6, CapacidadTanqueLitros = 50, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 30000, VidaUtilAnticongelanteKm = 40000, VidaUtilFrenosKm = 35000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 11, Marca = "Mazda", Modelo = "Mazda3", Tipo = "Sedán", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 14.0, CapacidadTanqueLitros = 51, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 40000, VidaUtilAnticongelanteKm = 45000, VidaUtilFrenosKm = 35000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 12, Marca = "Mazda", Modelo = "CX-5", Tipo = "Camioneta (SUV)", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 12.5, CapacidadTanqueLitros = 56, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 40000, VidaUtilAnticongelanteKm = 45000, VidaUtilFrenosKm = 35000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 13, Marca = "Hyundai", Modelo = "Grand i10", Tipo = "Sedán", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 16.8, CapacidadTanqueLitros = 37, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 25000, VidaUtilAnticongelanteKm = 40000, VidaUtilFrenosKm = 30000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 14, Marca = "Hyundai", Modelo = "Creta", Tipo = "Camioneta (SUV)", AnioInicio = 2021, AnioFin = 2026, ConsumoGasolinaIdealKmL = 14.0, CapacidadTanqueLitros = 50, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 30000, VidaUtilAnticongelanteKm = 40000, VidaUtilFrenosKm = 35000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 15, Marca = "Ford", Modelo = "Mustang", Tipo = "Deportivo", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 9.5, CapacidadTanqueLitros = 61, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 40000, VidaUtilAnticongelanteKm = 45000, VidaUtilFrenosKm = 30000, VidaUtilFiltrosKm = 15000 },
        new() { Id = 16, Marca = "Ford", Modelo = "Ranger", Tipo = "Camioneta (Pickup)", AnioInicio = 2020, AnioFin = 2026, ConsumoGasolinaIdealKmL = 10.8, CapacidadTanqueLitros = 80, VidaUtilAceiteKm = 10000, VidaUtilBujiasKm = 40000, VidaUtilAnticongelanteKm = 50000, VidaUtilFrenosKm = 40000, VidaUtilFiltrosKm = 15000 },
    };

    public static IReadOnlyList<string> GetMarcas() =>
        Entries.Select(e => e.Marca).Distinct().ToList();

    public static IReadOnlyList<string> GetModelosPorMarca(string marca) =>
        Entries.Where(e => e.Marca.Equals(marca, StringComparison.OrdinalIgnoreCase))
            .Select(e => e.Modelo)
            .ToList();

    public static IReadOnlyList<int> GetAniosPorModelo(string marca, string modelo)
    {
        var entry = Find(marca, modelo);
        if (entry is null) return Array.Empty<int>();
        return Enumerable.Range(entry.AnioInicio, entry.AnioFin - entry.AnioInicio + 1)
            .Reverse()
            .ToList();
    }

    public static VehicleCatalogEntry? Find(string? marca, string? modelo) =>
        Entries.FirstOrDefault(e =>
            e.Marca.Equals(marca?.Trim(), StringComparison.OrdinalIgnoreCase) &&
            e.Modelo.Equals(modelo?.Trim(), StringComparison.OrdinalIgnoreCase));

    public static readonly IReadOnlyList<string> PiezasDisponibles = new[]
    {
        "Bujías",
        "Balatas",
        "Bobinas",
        "Filtro de aire",
        "Filtro de aceite",
        "Filtro de gasolina",
        "Batería",
        "Amortiguadores",
        "Banda de distribución",
        "Llantas"
    };

    public static readonly IReadOnlyList<string> FluidosDisponibles = new[]
    {
        "Gasolina",
        "Aceite de motor",
        "Aceite de transmisión",
        "Anticongelante",
        "Líquido de frenos",
        "Líquido de dirección hidráulica",
        "Líquido limpiaparabrisas"
    };

    public static int GetDefaultLifeKm(string itemNombre, VehicleCatalogEntry? entry = null)
    {
        var lower = itemNombre.ToLowerInvariant();
        if (lower.Contains("aceite de transmisi")) return 60000;
        if (lower.Contains("aceite")) return entry?.VidaUtilAceiteKm ?? 10000;
        if (lower.Contains("buj")) return entry?.VidaUtilBujiasKm ?? 30000;
        if (lower.Contains("anticongelante")) return entry?.VidaUtilAnticongelanteKm ?? 40000;
        if (lower.Contains("balata") || lower.Contains("freno")) return entry?.VidaUtilFrenosKm ?? 35000;
        if (lower.Contains("filtro")) return entry?.VidaUtilFiltrosKm ?? 15000;
        if (lower.Contains("bobina")) return 60000;
        if (lower.Contains("bater")) return 50000;
        if (lower.Contains("amortiguador")) return 60000;
        if (lower.Contains("banda")) return 80000;
        if (lower.Contains("llanta")) return 45000;
        if (lower.Contains("gasolina")) return 500;
        return 20000;
    }
}
