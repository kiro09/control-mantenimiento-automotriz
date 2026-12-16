using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class OwnerTransferPage : ContentPage
{
    private readonly DataStore _store;
    private string _sentCode = string.Empty;

    public OwnerTransferPage(DataStore store)
    {
        InitializeComponent();
        _store = store;
    }

    public OwnerTransferPage() : this(MauiProgram.Services.GetRequiredService<DataStore>()) { }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        VinEntry.Text = _store.Vehicle.Vin;
    }

    private async void OnSendCodeClicked(object? sender, EventArgs e)
    {
        _sentCode = Random.Shared.Next(1000, 9999).ToString();
        await DisplayAlert("Código de confirmación", $"Código generado para confirmar la transferencia: {_sentCode}", "OK");
    }

    private async void OnTransferClicked(object? sender, EventArgs e)
    {
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var code = $"{Code1.Text}{Code2.Text}{Code3.Text}{Code4.Text}";
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || code.Length != 4 || !code.All(char.IsDigit))
        {
            await DisplayAlert("Faltan datos", "Escribe el correo del nuevo dueño y el código de 4 dígitos.", "OK");
            return;
        }

        if (string.IsNullOrEmpty(_sentCode) || code != _sentCode)
        {
            await DisplayAlert("Código incorrecto", "El código de confirmación no coincide. Genéralo de nuevo.", "OK");
            return;
        }

        var confirm = await DisplayAlert("Confirmar transferencia",
            $"¿Seguro que deseas transferir el {_store.Vehicle.NombreCompleto} y todo su historial a {email}? Esta acción no se puede deshacer.",
            "Transferir", "Cancelar");
        if (!confirm) return;

        var (ok, message) = await _store.TransferActiveVehicleAsync(email);
        await DisplayAlert(ok ? "Transferencia completada" : "No se pudo transferir", message, "OK");
        if (ok)
        {
            if (_store.Vehicle.Id > 0)
                await Shell.Current.GoToAsync("//Inicio");
            else
                await Shell.Current.GoToAsync($"{nameof(VehicleSetupPage)}?mode=add");
        }
    }

    private async void OnBackTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
