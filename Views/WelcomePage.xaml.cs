using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class WelcomePage : ContentPage
{
    private readonly DataStore _store;

    public WelcomePage(DataStore store)
    {
        InitializeComponent();
        _store = store;
    }

    public WelcomePage() : this(MauiProgram.Services.GetRequiredService<DataStore>()) { }

    private async void OnCreateAccountClicked(object? sender, EventArgs e)
    {
        _store.PendingRegistration = null;
        await Shell.Current.GoToAsync(nameof(RegisterPage));
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(LoginPage));
    }
}
