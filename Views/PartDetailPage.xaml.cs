using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class PartDetailPage : ContentPage
{
    private readonly DataStore _store;
    private readonly ConsumptionService _consumption;

    public PartDetailPage(DataStore store, ConsumptionService consumption)
    {
        InitializeComponent();
        _store = store;
        _consumption = consumption;
    }

    public PartDetailPage() : this(
        MauiProgram.Services.GetRequiredService<DataStore>(),
        MauiProgram.Services.GetRequiredService<ConsumptionService>()) { }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        var part = _store.SelectedPart ?? _store.Parts.FirstOrDefault();
        if (part is null) return;

        _store.SelectedPart = part;
        PartTitleLabel.Text = part.Nombre;
        var color = Color.FromArgb(part.ColorHex);
        PercentLabel.Text = $"{part.PorcentajeVidaUtil:0}%";
        PercentLabel.TextColor = color;
        RemainingLabel.Text = $"Quedan {part.KmRestantes:N0} km de {part.KmVidaUtilIdeal:N0} km ideales";
        LifeBar.Progress = part.Progreso;
        LifeBar.ProgressColor = color;

        var recorridos = Math.Max(0, _store.Vehicle.KilometrajeActual - part.KmUltimoCambio);
        LastChangeLabel.Text = part.UltimoCambio is null
            ? "Sin cambios registrados"
            : $"{recorridos:N0} km recorridos desde el cambio (a los {part.KmUltimoCambio:N0} km) • {part.UltimoCambio:dd MMM yyyy}";

        AlertLabel.Text = part.KmRestantes <= 500
            ? "Cambio urgente recomendado"
            : part.PorcentajeVidaUtil <= 25 || part.KmRestantes <= 1500
                ? "Desgaste próximo: programa su cambio"
                : "Dentro de su vida útil ideal";
        AlertLabel.TextColor = color;

        HistoryView.ItemsSource = _store.Records.Where(r => r.Tipo == part.Nombre).OrderByDescending(r => r.Fecha).ToList();
    }

    private async void OnRegisterChangeClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(RegisterMaintenancePage));
    }

    private async void OnRecommendationsClicked(object? sender, EventArgs e)
    {
        var part = _store.SelectedPart ?? _store.Parts.FirstOrDefault();
        if (part is null) return;
        var tips = string.Join("\n• ", _consumption.Recomendaciones(part.Nombre));
        await DisplayAlert($"Recomendaciones: {part.Nombre}", $"• {tips}", "OK");
    }

    private async void OnBackTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
