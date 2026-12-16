using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class LoginPage : ContentPage
{
    private readonly DataStore _store;

    public LoginPage(DataStore store)
    {
        InitializeComponent();
        _store = store;
    }

    public LoginPage() : this(MauiProgram.Services.GetRequiredService<DataStore>()) { }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert("Faltan datos", "Escribe tu correo electrónico y contraseña.", "OK");
            return;
        }

        var (ok, error, needsVehicle) = await _store.LoginAsync(email, password);
        if (!ok)
        {
            await DisplayAlert("No se pudo iniciar sesión", error ?? "Credenciales inválidas.", "OK");
            return;
        }

        if (needsVehicle)
            await Shell.Current.GoToAsync($"{nameof(VehicleSetupPage)}?mode=add");
        else
            await Shell.Current.GoToAsync("//Inicio");
    }

    private async void OnCreateAccountTapped(object? sender, EventArgs e)
    {
        _store.PendingRegistration = null;
        await Shell.Current.GoToAsync(nameof(RegisterPage));
    }

    private async void OnForgotPasswordTapped(object? sender, EventArgs e)
    {
        var email = await DisplayPromptAsync("Recuperar contraseña", "Escribe el correo electrónico de tu cuenta:", "Siguiente", "Cancelar", initialValue: EmailEntry.Text ?? string.Empty, keyboard: Keyboard.Email);
        if (string.IsNullOrWhiteSpace(email)) return;

        var personalId = await DisplayPromptAsync("Verificación", "Escribe tu identificación personal (CURP / ID) registrada:", "Siguiente", "Cancelar");
        if (string.IsNullOrWhiteSpace(personalId)) return;

        var newPass = await DisplayPromptAsync("Nueva contraseña", "Escribe tu nueva contraseña (mínimo 4 caracteres):", "Guardar", "Cancelar");
        if (string.IsNullOrWhiteSpace(newPass) || newPass.Length < 4)
        {
            await DisplayAlert("Contraseña inválida", "La contraseña debe tener al menos 4 caracteres.", "OK");
            return;
        }

        var (ok, error) = await _store.ResetPasswordAsync(email, personalId, newPass);
        await DisplayAlert(ok ? "Contraseña actualizada" : "No se pudo restablecer",
            ok ? "Ya puedes iniciar sesión con tu nueva contraseña." : (error ?? "Datos incorrectos."), "OK");
    }

    private async void OnBackTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
