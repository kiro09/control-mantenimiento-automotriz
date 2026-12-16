using ControlMantenimientoAutomotriz.Models;
using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class AlertsPage : ContentPage
{
    private readonly DataStore _store;

    public AlertsPage(DataStore store)
    {
        InitializeComponent();
        _store = store;
    }

    public AlertsPage() : this(MauiProgram.Services.GetRequiredService<DataStore>()) { }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _store.RecalculatePartLifeAsync(notify: true);
        await _store.SaveAsync();
        Refresh();
    }

    private void Refresh()
    {
        var unread = _store.Alerts.Count(a => !a.Leida);
        CountLabel.Text = unread == 0 ? "Sin alertas pendientes" : $"{unread} alerta(s) activa(s)";
        CountLabel.TextColor = unread == 0 ? Color.FromArgb("#1B9E6B") : Color.FromArgb("#E5484D");
        AlertsView.ItemsSource = _store.Alerts.OrderBy(a => a.Leida).ThenByDescending(a => a.Fecha).ToList();
    }

    private async void OnAlertSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is AlertItem alert)
        {
            alert.Leida = true;
            AlertsView.SelectedItem = null;
            await _store.SaveAsync();
            Refresh();

            var matchingPart = _store.Parts.FirstOrDefault(p =>
                alert.Titulo.Contains(p.Nombre, StringComparison.OrdinalIgnoreCase));
            if (matchingPart is not null)
            {
                _store.SelectedPart = matchingPart;
                await Shell.Current.GoToAsync(nameof(PartDetailPage));
            }
            else if (alert.Titulo.Contains("anticongelante", StringComparison.OrdinalIgnoreCase) ||
                     alert.Titulo.Contains("gasolina", StringComparison.OrdinalIgnoreCase) ||
                     alert.Titulo.Contains("aceite", StringComparison.OrdinalIgnoreCase))
            {
                await Shell.Current.GoToAsync(nameof(ConsumptionPage));
            }
            else if (alert.Titulo.Contains("Calibración", StringComparison.OrdinalIgnoreCase))
            {
                await Shell.Current.GoToAsync(nameof(SettingsPage));
            }
        }
    }

    private async void OnMarkAllReadClicked(object? sender, EventArgs e)
    {
        foreach (var alert in _store.Alerts)
            alert.Leida = true;
        await _store.SaveAsync();
        Refresh();
        await Shell.Current.GoToAsync("//Inicio");
    }
}
