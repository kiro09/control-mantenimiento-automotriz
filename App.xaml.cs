using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var shell = MauiProgram.Services.GetService<AppShell>() ?? new AppShell();
        return new Window(shell);
    }
}
