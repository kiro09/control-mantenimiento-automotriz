using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class RegisterPage : ContentPage
{
    private readonly DataStore _store;

    public RegisterPage(DataStore store)
    {
        InitializeComponent();
        _store = store;
    }

    public RegisterPage() : this(MauiProgram.Services.GetRequiredService<DataStore>()) { }

    private async void OnContinueClicked(object? sender, EventArgs e)
    {
        var name = NameEntry.Text?.Trim() ?? string.Empty;
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var personalId = PersonalIdEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;
        var confirm = ConfirmPasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(personalId) ||
            string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert("Faltan datos", "Completa tu nombre, correo, identificación personal y contraseña.", "OK");
            return;
        }

        if (!email.Contains('@') || !email.Contains('.'))
        {
            await DisplayAlert("Correo inválido", "Escribe un correo electrónico válido.", "OK");
            return;
        }

        if (password.Length < 4)
        {
            await DisplayAlert("Contraseña corta", "La contraseña debe tener al menos 4 caracteres.", "OK");
            return;
        }

        if (password != confirm)
        {
            await DisplayAlert("Contraseñas distintas", "Las contraseñas no coinciden.", "OK");
            return;
        }

        if (await _store.EmailExistsAsync(email))
        {
            await DisplayAlert("Correo ya registrado", "Ya existe una cuenta con ese correo. Inicia sesión o usa otro correo.", "OK");
            return;
        }

        _store.PendingRegistration = new PendingRegistrationData
        {
            NombreCompleto = name,
            Correo = email,
            IdentificacionPersonal = personalId,
            Password = password
        };

        await Shell.Current.GoToAsync($"{nameof(VehicleSetupPage)}?mode=create");
    }

    private async void OnBackTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
