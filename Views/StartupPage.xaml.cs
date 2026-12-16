using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class StartupPage : ContentPage
{
    private readonly DataStore _store;
    private readonly BackupService _backup;
    private bool _started;

    public StartupPage(DataStore store, BackupService backup)
    {
        InitializeComponent();
        _store = store;
        _backup = backup;
    }

    public StartupPage() : this(
        MauiProgram.Services.GetRequiredService<DataStore>(),
        MauiProgram.Services.GetRequiredService<BackupService>()) { }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_started)
            _ = InitializeAppAsync();
    }

    private async Task InitializeAppAsync()
    {
        _started = true;
        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        RetryButton.IsVisible = false;
        ErrorLabel.IsVisible = false;
        StatusLabel.Text = "Preparando tus datos…";

        bool hasSession;
        try
        {
            hasSession = await _store.TryRestoreSessionAsync();
        }
        catch (Exception ex)
        {
            _started = false;
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
            StatusLabel.Text = "No se pudieron cargar los datos.";
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
            RetryButton.IsVisible = true;
            return;
        }

        string? backupError = null;
        if (hasSession)
        {
            try
            {
                if (_backup.ShouldBackupNow())
                    await _backup.ExportAsync();
            }
            catch (Exception ex)
            {
                backupError = ex.Message;
            }
        }

        await Shell.Current.GoToAsync(hasSession ? "//Inicio" : "//Bienvenida");
        if (backupError is not null)
            await Shell.Current.DisplayAlert("Respaldo local", $"Se cargaron tus datos, pero no se pudo crear el respaldo automático: {backupError}", "OK");
    }

    private async void OnRetryClicked(object? sender, EventArgs e)
    {
        await InitializeAppAsync();
    }
}
