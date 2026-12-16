using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class SettingsPage : ContentPage
{
    private readonly DataStore _store;
    private readonly BackupService _backup;
    private readonly GpsTrackingService _gps;
    private readonly NotificationService _notifications;
    private bool _syncingSwitches;

    public SettingsPage(DataStore store, BackupService backup, GpsTrackingService gps, NotificationService notifications)
    {
        InitializeComponent();
        _store = store;
        _backup = backup;
        _gps = gps;
        _notifications = notifications;

        Backup24h.IsChecked = _backup.Frequency == "24h";
        Backup7d.IsChecked = _backup.Frequency == "7d";
        BackupMes.IsChecked = _backup.Frequency == "mes";
        UpdateLastBackupLabel();
    }

    public SettingsPage() : this(
        MauiProgram.Services.GetRequiredService<DataStore>(),
        MauiProgram.Services.GetRequiredService<BackupService>(),
        MauiProgram.Services.GetRequiredService<GpsTrackingService>(),
        MauiProgram.Services.GetRequiredService<NotificationService>()) { }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _syncingSwitches = true;
        GpsSwitch.IsToggled = _gps.IsTracking;
        NotificationsSwitch.IsToggled = _notifications.IsEnabled;
        KmTableroEntry.Text = ((int)Math.Round(_store.Vehicle.KilometrajeActual)).ToString();
        CalibrationFrequencyPicker.SelectedIndex = _store.Vehicle.FrecuenciaCalibracion switch
        {
            "6m" => 1,
            "12m" => 2,
            _ => 0
        };
        UpdateCalibrationLabel();
        _syncingSwitches = false;
    }

    private void UpdateLastBackupLabel()
    {
        LastBackupLabel.Text = _backup.LastBackupUtc is null
            ? "Última copia: aún no se ha hecho ninguna"
            : $"Última copia local: {_backup.LastBackupUtc.Value.ToLocalTime():dd MMM yyyy, HH:mm}";
    }

    private void UpdateCalibrationLabel()
    {
        CalibrationLabel.Text = $"Próxima calibración: {_store.Vehicle.ProximaCalibracion:dd MMM yyyy}";
    }

    private void OnBackupFrequencyChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (!e.Value || sender is not RadioButton radio)
            return;
        _backup.Frequency = radio == Backup7d ? "7d" : radio == BackupMes ? "mes" : "24h";
    }

    private async void OnBackupNowClicked(object? sender, EventArgs e)
    {
        var path = await _backup.ExportAsync();
        UpdateLastBackupLabel();
        await DisplayAlert("Copia de seguridad", $"Respaldo guardado en:\n{path}", "OK");
    }

    private async void OnRestoreBackupClicked(object? sender, EventArgs e)
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Selecciona un respaldo JSON",
            FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                [DevicePlatform.iOS] = new[] { "public.json" },
                [DevicePlatform.Android] = new[] { "application/json" },
                [DevicePlatform.WinUI] = new[] { ".json" },
                [DevicePlatform.MacCatalyst] = new[] { "public.json" }
            })
        });
        if (file is null) return;
        var confirm = await DisplayAlert("Restaurar respaldo", "La restauración reemplazará los datos de tu vehículo actual. ¿Continuar?", "Restaurar", "Cancelar");
        if (!confirm) return;
        var restored = await _backup.RestoreAsync(file.FullPath);
        await DisplayAlert(restored ? "Respaldo restaurado" : "No se pudo restaurar", restored ? "Los datos locales se actualizaron." : "El archivo no existe o no tiene un formato válido.", "OK");
        if (restored) await Shell.Current.GoToAsync("//Inicio");
    }

    private async void OnCalibrationFrequencyChanged(object? sender, EventArgs e)
    {
        if (_syncingSwitches) return;
        var months = CalibrationFrequencyPicker.SelectedIndex switch
        {
            1 => 6,
            2 => 12,
            _ => 1
        };
        _store.Vehicle.FrecuenciaCalibracion = months == 6 ? "6m" : months == 12 ? "12m" : "1m";
        _store.Vehicle.ProximaCalibracion = DateTime.Today.AddMonths(months);
        UpdateCalibrationLabel();
        await _store.SaveAsync();
    }

    private async void OnCalibrateClicked(object? sender, EventArgs e)
    {
        if (!NumberParser.TryParseKilometers(KmTableroEntry.Text, out var km) || km <= 0)
        {
            await DisplayAlert("Faltan datos", "Escribe el kilometraje que marca el tablero.", "OK");
            return;
        }

        _store.ReplaceDemoWithRealData();
        _store.Vehicle.KilometrajeActual = km;
        var months = _store.Vehicle.FrecuenciaCalibracion switch
        {
            "6m" => 6,
            "12m" => 12,
            _ => 1
        };
        _store.Vehicle.ProximaCalibracion = DateTime.Today.AddMonths(months);
        await _store.RecalculatePartLifeAsync(notify: true);
        await _store.SaveAsync();
        UpdateCalibrationLabel();
        await DisplayAlert("Calibración", $"Kilometraje calibrado a {km:N0} km.", "OK");
    }

    private async void OnGpsToggled(object? sender, ToggledEventArgs e)
    {
        if (_syncingSwitches) return;
        if (e.Value)
            await _gps.StartTrackingAsync();
        else
            _gps.PauseTracking();
    }

    private void OnNotificationsToggled(object? sender, ToggledEventArgs e)
    {
        if (_syncingSwitches) return;
        _notifications.IsEnabled = e.Value;
    }
}
