using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class ProfilePage : ContentPage
{
    private readonly DataStore _store;

    public ProfilePage(DataStore store)
    {
        InitializeComponent();
        _store = store;
    }

    public ProfilePage() : this(MauiProgram.Services.GetRequiredService<DataStore>()) { }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        var user = _store.CurrentUser;
        InitialsLabel.Text = user?.Iniciales ?? "U";
        FullNameLabel.Text = user?.NombreCompleto ?? "Usuario";
        EmailLabel.Text = user?.Correo ?? string.Empty;

        VehicleLabel.Text = _store.Vehicle.Id > 0 ? _store.Vehicle.NombreCompleto : "Sin vehículo activo";
        VinLabel.Text = _store.Vehicle.Id > 0
            ? $"VIN {_store.Vehicle.Vin}  •  {_store.Vehicle.KilometrajeActual:N0} km"
            : "Agrega un vehículo para comenzar";
        SwitchVehicleLabel.IsVisible = _store.UserVehicles.Count > 1;
    }

    private async void OnEditVehicleTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync($"{nameof(VehicleSetupPage)}?mode=edit");
    }

    private async void OnAddVehicleTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync($"{nameof(VehicleSetupPage)}?mode=add");
    }

    private async void OnSwitchVehicleTapped(object? sender, EventArgs e)
    {
        if (_store.UserVehicles.Count <= 1) return;
        var options = _store.UserVehicles
            .Select(v => $"{v.NombreCompleto} ({v.Vin})")
            .ToArray();

        var chosen = await DisplayActionSheet("Seleccionar vehículo activo", "Cancelar", null, options);
        if (string.IsNullOrEmpty(chosen) || chosen == "Cancelar") return;

        var idx = Array.IndexOf(options, chosen);
        if (idx >= 0 && idx < _store.UserVehicles.Count)
        {
            await _store.SwitchActiveVehicleAsync(_store.UserVehicles[idx].Id);
            OnAppearing();
        }
    }

    private async void OnBackupTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(SettingsPage));
    }

    private async void OnOwnerTransferTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(OwnerTransferPage));
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        var confirm = await DisplayAlert("Cerrar sesión", "¿Seguro que quieres cerrar sesión?", "Sí", "Cancelar");
        if (confirm)
        {
            _store.Logout();
            await Shell.Current.GoToAsync("//Bienvenida");
        }
    }
}
