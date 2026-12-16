using ControlMantenimientoAutomotriz.Models;
using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class HomePage : ContentPage
{
    private readonly DataStore _store;
    private readonly GpsTrackingService _gps;

    public HomePage(DataStore store, GpsTrackingService gps)
    {
        InitializeComponent();
        _store = store;
        _gps = gps;
    }

    public HomePage() : this(
        MauiProgram.Services.GetRequiredService<DataStore>(),
        MauiProgram.Services.GetRequiredService<GpsTrackingService>()) { }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        DemoBanner.IsVisible = _store.IsDemoData;
        GreetingLabel.Text = $"Hola, {_store.CurrentUser?.PrimerNombre ?? "Usuario"}";
        VehicleLabel.Text = $"{_store.Vehicle.NombreCompleto}  •  {_store.Vehicle.KilometrajeActual:N0} km";

        var avgHealth = _store.Parts.Count > 0 ? _store.Parts.Average(p => p.PorcentajeVidaUtil) : 100.0;
        var healthState = avgHealth >= 60 ? "Bueno" : avgHealth >= 30 ? "Regular" : "Crítico";
        var healthColor = avgHealth >= 60
            ? Color.FromArgb("#1B9E6B")
            : avgHealth >= 30
                ? Color.FromArgb("#F5A623")
                : Color.FromArgb("#E5484D");

        HealthPercentLabel.Text = $"{avgHealth:0}%  •  {healthState}";
        HealthBar.Progress = Math.Clamp(avgHealth / 100.0, 0, 1);
        HealthBar.ProgressColor = healthColor;
        HealthBadge.BackgroundColor = healthColor;
        HealthBadgeLabel.Text = avgHealth >= 60 ? "Buen estado" : avgHealth >= 30 ? "Atención" : "Crítico";

        KmHoyLabel.Text = $"{_store.KmRecorridosHoy + _gps.TotalKm:0.#} km";
        var ultimo = _store.FuelLoads.OrderByDescending(f => f.Fecha).FirstOrDefault(f => f.KmPorLitro > 0);
        ConsumoLabel.Text = ultimo is null ? "—" : $"{ultimo.KmPorLitro:0.0} km/L";
        ConsumoIdealLabel.Text = $"Ideal: {_store.Vehicle.ConsumoIdealKmL:0.0} km/L";

        PartsView.ItemsSource = _store.Parts.OrderBy(p => p.PorcentajeVidaUtil).Take(3).ToList();

        var gpsAvailable = await _gps.CheckGpsServiceAvailabilityAsync();
        if (!gpsAvailable || (!_gps.IsTracking && !_gps.IsPaused))
        {
            GpsStatusLabel.Text = "○  GPS detenido";
            GpsStatusLabel.TextColor = Color.FromArgb("#6B7A88");
        }
        else if (_gps.IsPaused)
        {
            GpsStatusLabel.Text = "○  GPS en pausa";
            GpsStatusLabel.TextColor = Color.FromArgb("#F5A623");
        }
        else
        {
            GpsStatusLabel.Text = "●  GPS activo";
            GpsStatusLabel.TextColor = Color.FromArgb("#1B9E6B");
        }
    }

    private async void OnPartSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is PartStatus part)
        {
            _store.SelectedPart = part;
            PartsView.SelectedItem = null;
            await Shell.Current.GoToAsync(nameof(PartDetailPage));
        }
    }

    private async void OnRegisterMaintenanceClicked(object? sender, EventArgs e)
    {
        _store.SelectedPart = null;
        await Shell.Current.GoToAsync(nameof(RegisterMaintenancePage));
    }
}
