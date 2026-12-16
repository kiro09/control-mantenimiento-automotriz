namespace ControlMantenimientoAutomotriz.Services;

/// <summary>
/// Cálculo de consumo de combustible y detección de consumo anormal,
/// comparado con el consumo ideal del vehículo.
/// </summary>
public class ConsumptionService
{
    /// <summary>km/L recorridos entre dos cargas.</summary>
    public double CalcularKmPorLitro(double kmRecorridos, double litros)
    {
        if (litros <= 0 || kmRecorridos <= 0)
            return 0;
        return Math.Round(kmRecorridos / litros, 1);
    }

    /// <summary>
    /// Consumo anormal cuando el rendimiento real cae más de un 15% por debajo
    /// del ideal del vehículo.
    /// </summary>
    public bool EsConsumoAnormal(double kmPorLitroReal, double kmPorLitroIdeal)
    {
        if (kmPorLitroIdeal <= 0 || kmPorLitroReal <= 0)
            return false;
        return kmPorLitroReal < kmPorLitroIdeal * 0.85;
    }

    public string ResumenConsumo(double kmPorLitroReal, double kmPorLitroIdeal)
    {
        if (kmPorLitroReal <= 0)
            return "Sin datos de consumo todavía.";
        var estado = EsConsumoAnormal(kmPorLitroReal, kmPorLitroIdeal) ? "anormal" : "dentro de lo ideal";
        return $"{kmPorLitroReal:0.0} km/L • consumo {estado} (ideal: {kmPorLitroIdeal:0.0} km/L)";
    }

    /// <summary>Posibles causas de consumo excesivo según el fluido.</summary>
    public IReadOnlyList<string> Recomendaciones(string fluido)
    {
        return fluido.ToLowerInvariant() switch
        {
            var f when f.Contains("aceite") => new[]
            {
                "Anillos del pistón o sellos de válvula desgastados",
                "Fuga en el cárter o en la junta de la tapa de válvulas",
                "Válvula PCV obstruida o dañada",
                "Usar un aceite con la viscosidad recomendada por el fabricante"
            },
            var f when f.Contains("anticongelante") => new[]
            {
                "Fuga en mangueras o radiador",
                "Tapón del radiador dañado",
                "Junta de culata desgastada",
                "Bomba de agua con fuga"
            },
            var f when f.Contains("gasolina") => new[]
            {
                "Filtro de aire sucio",
                "Bujías desgastadas o inyectores sucios",
                "Presión baja en las llantas",
                "Conducción con aceleraciones bruscas frecuentes"
            },
            _ => new[]
            {
                "Revisar fugas visibles en el compartimento del motor",
                "Verificar el nivel con el motor frío y en superficie plana",
                "Consultar el manual del vehículo para el intervalo ideal"
            }
        };
    }
}
