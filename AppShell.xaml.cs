using ControlMantenimientoAutomotriz.Services;
using ControlMantenimientoAutomotriz.Views;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(nameof(WelcomePage), typeof(WelcomePage));
        Routing.RegisterRoute(nameof(LoginPage), typeof(LoginPage));
        Routing.RegisterRoute(nameof(RegisterPage), typeof(RegisterPage));
        Routing.RegisterRoute(nameof(VehicleSetupPage), typeof(VehicleSetupPage));
        Routing.RegisterRoute(nameof(PartDetailPage), typeof(PartDetailPage));
        Routing.RegisterRoute(nameof(RegisterMaintenancePage), typeof(RegisterMaintenancePage));
        Routing.RegisterRoute(nameof(RegisterFuelPage), typeof(RegisterFuelPage));
        Routing.RegisterRoute(nameof(ConsumptionPage), typeof(ConsumptionPage));
        Routing.RegisterRoute(nameof(OwnerTransferPage), typeof(OwnerTransferPage));
        Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));

        var notifications = MauiProgram.Services.GetService<NotificationService>();
        if (notifications is not null)
        {
            notifications.InAppNotificationRaised += (_, args) =>
            {
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    if (CurrentPage is HomePage or AlertsPage or TripsPage or RegisterFuelPage or SettingsPage)
                        await DisplayAlert($"Aviso: {args.Title}", args.Message, "Entendido");
                });
            };
        }
    }
}
