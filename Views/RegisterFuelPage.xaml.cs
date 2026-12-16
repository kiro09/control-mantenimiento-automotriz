using ControlMantenimientoAutomotriz.Models;
using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class RegisterFuelPage : ContentPage
{
    private readonly DataStore _store;
    private readonly ConsumptionService _consumption;
    private readonly NotificationService _notifications;

    public RegisterFuelPage(DataStore store, ConsumptionService consumption, NotificationService notifications)
    {
        InitializeComponent();
        _store = store;
        _consumption = consumption;
        _notifications = notifications;
        NivelAntesPicker.SelectedIndex = 1;
        NivelDespuesPicker.SelectedIndex = 3;
    }

    public RegisterFuelPage() : this(
        MauiProgram.Services.GetRequiredService<DataStore>(),
        MauiProgram.Services.GetRequiredService<ConsumptionService>(),
        MauiProgram.Services.GetRequiredService<NotificationService>()) { }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        IdealLabel.Text = $"Ideal de tu {_store.Vehicle.Modelo}: {_store.Vehicle.ConsumoIdealKmL:0.0} km/L";
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (!NumberParser.TryParseDecimal(LitrosEntry.Text, out var litros) || litros <= 0)
        {
            await DisplayAlert("Faltan datos", "Escribe cuántos litros cargaste.", "OK");
            return;
        }

        _store.ReplaceDemoWithRealData();
        var anterior = _store.FuelLoads.OrderByDescending(f => f.Fecha).FirstOrDefault();
        if (anterior is not null && _store.Vehicle.KilometrajeActual <= anterior.Kilometraje)
        {
            await DisplayAlert("Kilometraje inválido", "El kilometraje actual debe ser mayor que el de la carga anterior.", "OK");
            return;
        }

        var tanqueLleno = NivelDespuesPicker.SelectedItem?.ToString() == "Lleno";
        var periodoCompleto = anterior?.NivelDespues == "Lleno" && tanqueLleno;
        var kmRecorridos = periodoCompleto ? _store.Vehicle.KilometrajeActual - anterior!.Kilometraje : 0;
        var kmPorLitro = periodoCompleto ? _consumption.CalcularKmPorLitro(kmRecorridos, litros) : 0;

        _store.FuelLoads.Insert(0, new FuelLoad
        {
            VehicleId = _store.Vehicle.Id,
            Fecha = DateTime.Now,
            Litros = litros,
            NivelAntes = NivelAntesPicker.SelectedItem?.ToString() ?? string.Empty,
            NivelDespues = NivelDespuesPicker.SelectedItem?.ToString() ?? string.Empty,
            Kilometraje = _store.Vehicle.KilometrajeActual,
            KmPorLitro = kmPorLitro
        });

        if (kmPorLitro > 0 && _consumption.EsConsumoAnormal(kmPorLitro, _store.Vehicle.ConsumoIdealKmL))
        {
            var titulo = "Consumo de gasolina anormal";
            var desc = $"Rendimiento de {kmPorLitro:0.0} km/L, por debajo del ideal de {_store.Vehicle.ConsumoIdealKmL:0.0} km/L.";
            _store.Alerts.Insert(0, new AlertItem
            {
                VehicleId = _store.Vehicle.Id,
                Titulo = titulo,
                Descripcion = desc,
                Nivel = "Alerta",
                Fecha = DateTime.Now
            });
            await _notifications.NotifyAsync(titulo, desc);
        }

        await _store.SaveAsync();
        EstimadoLabel.Text = periodoCompleto
            ? _consumption.ResumenConsumo(kmPorLitro, _store.Vehicle.ConsumoIdealKmL)
            : "Rendimiento pendiente: registra dos cargas consecutivas de tanque lleno.";
        await Shell.Current.GoToAsync(nameof(ConsumptionPage));
    }

    private async void OnBackTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
