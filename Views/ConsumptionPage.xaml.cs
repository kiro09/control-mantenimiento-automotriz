using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class ConsumptionPage : ContentPage
{
    private readonly DataStore _store;
    private readonly ConsumptionService _consumption;

    public ConsumptionPage(DataStore store, ConsumptionService consumption)
    {
        InitializeComponent();
        _store = store;
        _consumption = consumption;
    }

    public ConsumptionPage() : this(
        MauiProgram.Services.GetRequiredService<DataStore>(),
        MauiProgram.Services.GetRequiredService<ConsumptionService>()) { }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        var ultima = _store.FuelLoads.OrderByDescending(f => f.Fecha).FirstOrDefault(f => f.KmPorLitro > 0);
        var kmL = ultima?.KmPorLitro ?? 0;
        GasolinaLabel.Text = kmL <= 0 ? "Pendiente" : $"{kmL:0.0} km/L";
        GasolinaIdealLabel.Text = $"Ideal {_store.Vehicle.ConsumoIdealKmL:0.0} km/L";

        var oil = _store.Parts.FirstOrDefault(p => p.Nombre.Contains("aceite", StringComparison.OrdinalIgnoreCase));
        var coolant = _store.Parts.FirstOrDefault(p => p.Nombre.Contains("anticongelante", StringComparison.OrdinalIgnoreCase));

        OilStatusLabel.Text = oil is null
            ? "Sin datos de mantenimiento"
            : oil.ConsumoAnormal
                ? $"Consumo anormal detectado • {oil.KmRestantes:N0} km restantes"
                : $"Vida estimada: {oil.KmRestantes:N0} km";

        CoolantStatusLabel.Text = coolant is null
            ? "Sin datos de mantenimiento"
            : coolant.ConsumoAnormal
                ? $"Consumo anormal detectado • {coolant.KmRestantes:N0} km restantes"
                : $"Vida estimada: {coolant.KmRestantes:N0} km";

        var diagFluid = coolant?.ConsumoAnormal == true
            ? "anticongelante"
            : oil?.ConsumoAnormal == true
                ? "aceite"
                : "gasolina";
        CausasLabel.Text = "• " + string.Join("\n• ", _consumption.Recomendaciones(diagFluid));
    }

    private async void OnRegisterFuelClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(RegisterFuelPage));
    }
}
