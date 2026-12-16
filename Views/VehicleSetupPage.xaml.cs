using ControlMantenimientoAutomotriz.Models;
using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

[QueryProperty(nameof(Mode), "mode")]
public partial class VehicleSetupPage : ContentPage
{
    private readonly DataStore _store;
    private string _mode = string.Empty;
    private bool _loadedForMode;

    public string Mode
    {
        get => _mode;
        set
        {
            _mode = value ?? string.Empty;
            _loadedForMode = false;
        }
    }

    public VehicleSetupPage(DataStore store)
    {
        InitializeComponent();
        _store = store;
        MarcaPicker.ItemsSource = VehicleCatalog.GetMarcas().ToList();
    }

    public VehicleSetupPage() : this(MauiProgram.Services.GetRequiredService<DataStore>()) { }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_loadedForMode) return;
        _loadedForMode = true;

        var effectiveMode = !string.IsNullOrEmpty(_mode)
            ? _mode
            : (_store.PendingRegistration is not null ? "create" : (_store.Vehicle.Id > 0 ? "edit" : "add"));

        if (effectiveMode == "edit" && !_store.IsDemoData && _store.Vehicle.Id > 0)
        {
            TitleLabel.Text = "Editar vehículo";
            PreselectVehicle(_store.Vehicle);
        }
        else
        {
            TitleLabel.Text = effectiveMode == "add" ? "Agregar otro vehículo" : "Da de alta tu auto";
            ClearForm();
        }
    }

    private void ClearForm()
    {
        MarcaPicker.SelectedIndex = -1;
        ModeloPicker.ItemsSource = null;
        ModeloPicker.SelectedIndex = -1;
        ModeloPicker.IsEnabled = false;
        AnioPicker.ItemsSource = null;
        AnioPicker.SelectedIndex = -1;
        AnioPicker.IsEnabled = false;
        VinEntry.Text = string.Empty;
        KmEntry.Text = string.Empty;
    }

    private void PreselectVehicle(Vehicle vehicle)
    {
        var marcas = VehicleCatalog.GetMarcas().ToList();
        var marcaIdx = marcas.FindIndex(m => m.Equals(vehicle.Marca, StringComparison.OrdinalIgnoreCase));
        if (marcaIdx >= 0)
        {
            MarcaPicker.SelectedIndex = marcaIdx;
            var modelos = VehicleCatalog.GetModelosPorMarca(marcas[marcaIdx]).ToList();
            ModeloPicker.ItemsSource = modelos;
            ModeloPicker.IsEnabled = modelos.Count > 0;
            var modeloIdx = modelos.FindIndex(m => m.Equals(vehicle.Modelo, StringComparison.OrdinalIgnoreCase));
            if (modeloIdx >= 0)
            {
                ModeloPicker.SelectedIndex = modeloIdx;
                var anios = VehicleCatalog.GetAniosPorModelo(marcas[marcaIdx], modelos[modeloIdx]).Select(a => a.ToString()).ToList();
                AnioPicker.ItemsSource = anios;
                AnioPicker.IsEnabled = anios.Count > 0;
                var anioIdx = anios.IndexOf(vehicle.Año.ToString());
                if (anioIdx >= 0) AnioPicker.SelectedIndex = anioIdx;
            }
        }
        VinEntry.Text = vehicle.Vin;
        KmEntry.Text = ((int)Math.Round(vehicle.KilometrajeActual)).ToString();
    }

    private void OnMarcaChanged(object? sender, EventArgs e)
    {
        var marca = MarcaPicker.SelectedItem?.ToString();
        ModeloPicker.SelectedIndex = -1;
        AnioPicker.ItemsSource = null;
        AnioPicker.SelectedIndex = -1;
        AnioPicker.IsEnabled = false;

        if (string.IsNullOrWhiteSpace(marca))
        {
            ModeloPicker.ItemsSource = null;
            ModeloPicker.IsEnabled = false;
            return;
        }

        var modelos = VehicleCatalog.GetModelosPorMarca(marca).ToList();
        ModeloPicker.ItemsSource = modelos;
        ModeloPicker.IsEnabled = modelos.Count > 0;
    }

    private void OnModeloChanged(object? sender, EventArgs e)
    {
        var marca = MarcaPicker.SelectedItem?.ToString();
        var modelo = ModeloPicker.SelectedItem?.ToString();
        AnioPicker.SelectedIndex = -1;

        if (string.IsNullOrWhiteSpace(marca) || string.IsNullOrWhiteSpace(modelo))
        {
            AnioPicker.ItemsSource = null;
            AnioPicker.IsEnabled = false;
            return;
        }

        var anios = VehicleCatalog.GetAniosPorModelo(marca, modelo).Select(a => a.ToString()).ToList();
        AnioPicker.ItemsSource = anios;
        AnioPicker.IsEnabled = anios.Count > 0;
    }

    private void OnFieldFocused(object? sender, FocusEventArgs e)
    {
        if (sender is Entry entry && _store.IsDemoData)
        {
            if (entry == VinEntry && entry.Text == "3N1CN7AP5NL123456")
                entry.Text = string.Empty;
            if (entry == KmEntry && (entry.Text == "48,250" || entry.Text == "48250"))
                entry.Text = string.Empty;
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        var marca = MarcaPicker.SelectedItem?.ToString();
        var modelo = ModeloPicker.SelectedItem?.ToString();
        var anioStr = AnioPicker.SelectedItem?.ToString();

        if (string.IsNullOrWhiteSpace(marca) || string.IsNullOrWhiteSpace(modelo) || !int.TryParse(anioStr, out var año))
        {
            await DisplayAlert("Faltan datos", "Selecciona la marca, el modelo y el año disponible de tu vehículo.", "OK");
            return;
        }

        var vin = (VinEntry.Text ?? string.Empty).Trim().ToUpperInvariant();
        if (vin.Length != 17 || !vin.All(char.IsLetterOrDigit))
        {
            await DisplayAlert("VIN inválido", "El VIN debe tener exactamente 17 caracteres alfanuméricos.", "OK");
            return;
        }

        if (!NumberParser.TryParseKilometers(KmEntry.Text, out var km) || km < 0)
        {
            await DisplayAlert("Kilometraje inválido", "Escribe el kilometraje actual como un número entero.", "OK");
            return;
        }

        var catalogEntry = VehicleCatalog.Find(marca, modelo);
        var vehicle = new Vehicle
        {
            Marca = marca,
            Modelo = modelo,
            Año = año,
            Vin = vin,
            KilometrajeActual = km
        };

        var effectiveMode = !string.IsNullOrEmpty(_mode)
            ? _mode
            : (_store.PendingRegistration is not null ? "create" : (_store.Vehicle.Id > 0 ? "edit" : "add"));

        if (effectiveMode == "create")
        {
            if (_store.PendingRegistration is null)
            {
                await DisplayAlert("Faltan datos personales", "Completa primero los datos de tu cuenta.", "OK");
                await Shell.Current.GoToAsync("..");
                return;
            }

            var (ok, error) = await _store.RegisterAccountAndVehicleAsync(_store.PendingRegistration, vehicle, catalogEntry);
            if (!ok)
            {
                await DisplayAlert("No se pudo crear la cuenta", error ?? "Error al guardar.", "OK");
                return;
            }
            await Shell.Current.GoToAsync("//Inicio");
            return;
        }

        if (effectiveMode == "add")
        {
            await _store.AddVehicleToCurrentUserAsync(vehicle, catalogEntry);
            await Shell.Current.GoToAsync("//Inicio");
            return;
        }

        await _store.UpdateActiveVehicleAsync(vehicle, catalogEntry);
        await Shell.Current.GoToAsync("..");
    }

    private async void OnBackTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
