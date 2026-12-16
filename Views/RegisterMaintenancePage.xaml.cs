using System.Data;
using ControlMantenimientoAutomotriz.Models;
using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class RegisterMaintenancePage : ContentPage
{
    private readonly DataStore _store;
    private string _selectedCategory = "Pieza";

    public RegisterMaintenancePage(DataStore store)
    {
        InitializeComponent();
        _store = store;
    }

    public RegisterMaintenancePage() : this(MauiProgram.Services.GetRequiredService<DataStore>()) { }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        FechaPicker.Date = DateTime.Today;
        KmEntry.Text = ((int)Math.Floor(_store.LatestRegisteredKm)).ToString();

        if (_store.SelectedPart is not null)
        {
            var cat = _store.SelectedPart.Categoria == "Fluido" ? "Fluido" : "Pieza";
            SetCategory(cat, preselectItem: _store.SelectedPart.Nombre);
        }
        else
        {
            SetCategory(_selectedCategory, preselectItem: null);
        }
    }

    private void OnCategoryClicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string cat)
        {
            SetCategory(cat, preselectItem: null);
        }
    }

    private void SetCategory(string category, string? preselectItem)
    {
        _selectedCategory = category;

        var activeBg = Color.FromArgb("#0F2A43");
        var activeText = Colors.White;
        var inactiveBg = Color.FromArgb("#F4F6F8");
        var inactiveText = Color.FromArgb("#16232E");

        PiezaButton.BackgroundColor = category == "Pieza" ? activeBg : inactiveBg;
        PiezaButton.TextColor = category == "Pieza" ? activeText : inactiveText;
        FluidoButton.BackgroundColor = category == "Fluido" ? activeBg : inactiveBg;
        FluidoButton.TextColor = category == "Fluido" ? activeText : inactiveText;

        TipoLabel.Text = category == "Fluido" ? "Selecciona el fluido" : "Selecciona la pieza";

        var opciones = (category == "Fluido"
            ? VehicleCatalog.FluidosDisponibles
            : VehicleCatalog.PiezasDisponibles).ToList();

        TipoPicker.ItemsSource = opciones;
        if (!string.IsNullOrEmpty(preselectItem))
        {
            var idx = opciones.FindIndex(o => o.Equals(preselectItem, StringComparison.OrdinalIgnoreCase));
            TipoPicker.SelectedIndex = idx;
        }
        else
        {
            TipoPicker.SelectedIndex = -1;
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        var tipo = TipoPicker.SelectedItem?.ToString();
        if (string.IsNullOrWhiteSpace(tipo))
        {
            await DisplayAlert("Faltan datos", $"Selecciona {( _selectedCategory == "Fluido" ? "el fluido" : "la pieza" )}.", "OK");
            return;
        }

        var maxAllowedKm = Math.Ceiling(_store.LatestRegisteredKm);
        if (!NumberParser.TryParseKilometers(KmEntry.Text, out var km) || km < 0 || (maxAllowedKm > 0 && km > maxAllowedKm))
        {
            await DisplayAlert("Kilometraje inválido", $"El kilometraje del servicio debe ser válido y no superar el último registrado ({maxAllowedKm:N0} km).", "OK");
            return;
        }

        var costoDouble = 0d;
        if (!string.IsNullOrWhiteSpace(CostoEntry.Text) &&
            (!NumberParser.TryParseDecimal(CostoEntry.Text, out costoDouble) || costoDouble < 0))
        {
            await DisplayAlert("Costo inválido", "Escribe un costo válido igual o mayor que cero.", "OK");
            return;
        }
        var costo = (decimal)costoDouble;

        _store.ReplaceDemoWithRealData();

        DateTime? selectedDate = FechaPicker.Date;
        var fecha = selectedDate ?? DateTime.Today;

        _store.Records.Insert(0, new MaintenanceRecord
        {
            VehicleId = _store.Vehicle.Id,
            Tipo = tipo,
            Categoria = _selectedCategory,
            Fecha = fecha,
            Kilometraje = km,
            Costo = costo,
            Taller = TallerEntry.Text?.Trim() ?? string.Empty
        });

        // Gasolina no forma parte del desgaste mecánico fijo de piezas, pero los demás sí reinician vida útil.
        if (!tipo.Equals("Gasolina", StringComparison.OrdinalIgnoreCase))
        {
            var catalog = VehicleCatalog.Find(_store.Vehicle.Marca, _store.Vehicle.Modelo);
            var part = _store.Parts.FirstOrDefault(p => p.Nombre.Equals(tipo, StringComparison.OrdinalIgnoreCase));
            if (part is null)
            {
                var interval = VehicleCatalog.GetDefaultLifeKm(tipo, catalog);
                part = new PartStatus
                {
                    VehicleId = _store.Vehicle.Id,
                    Nombre = tipo,
                    Categoria = _selectedCategory,
                    KmVidaUtilIdeal = interval
                };
                _store.Parts.Add(part);
            }

            part.PorcentajeVidaUtil = 100;
            part.KmRestantes = part.KmVidaUtilIdeal;
            part.UltimoCambio = fecha;
            part.KmUltimoCambio = km;
            part.ConsumoAnormal = false;
        }

        await _store.RecalculatePartLifeAsync(notify: true);
        await _store.SaveAsync();
        await Shell.Current.GoToAsync("//Bitacora");
    }

    private async void OnBackTapped(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
