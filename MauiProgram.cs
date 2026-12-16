using ControlMantenimientoAutomotriz.Services;
using ControlMantenimientoAutomotriz.Views;
using Microsoft.Extensions.Logging;

namespace ControlMantenimientoAutomotriz;

public static class MauiProgram
{
    /// <summary>Proveedor de servicios de la app (para los constructores
    /// sin parámetros que Shell exige en las páginas del TabBar).</summary>
    public static IServiceProvider Services { get; private set; } = null!;

    public static MauiApp CreateMauiApp()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => LogCrash(e.ExceptionObject?.ToString() ?? "UnhandledException");
        TaskScheduler.UnobservedTaskException += (_, e) => { LogCrash(e.Exception?.ToString() ?? "UnobservedTaskException"); e.SetObserved(); };

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Servicios (singletons)
        builder.Services.AddSingleton<NotificationService>();
        builder.Services.AddSingleton<DataStore>();
        builder.Services.AddSingleton<ConsumptionService>();
        builder.Services.AddSingleton<GpsTrackingService>();
        builder.Services.AddSingleton<BackupService>();

        // Páginas (transient, resueltas por Shell con DI)
        builder.Services.AddTransient<WelcomePage>();
        builder.Services.AddTransient<StartupPage>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<RegisterPage>();
        builder.Services.AddTransient<VehicleSetupPage>();
        builder.Services.AddTransient<HomePage>();
        builder.Services.AddTransient<PartDetailPage>();
        builder.Services.AddTransient<LogbookPage>();
        builder.Services.AddTransient<RegisterMaintenancePage>();
        builder.Services.AddTransient<RegisterFuelPage>();
        builder.Services.AddTransient<ConsumptionPage>();
        builder.Services.AddTransient<TripsPage>();
        builder.Services.AddTransient<AlertsPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<OwnerTransferPage>();
        builder.Services.AddTransient<ProfilePage>();
        builder.Services.AddSingleton<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();
        Services = app.Services;
        return app;
    }

    private static void LogCrash(string text)
    {
        try
        {
            var path = Path.Combine(FileSystem.AppDataDirectory, "crash.log");
            File.AppendAllText(path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {text}\n\n");
        }
        catch
        {
            // Sin acceso al almacenamiento, no hay nada más que hacer.
        }
    }
}
