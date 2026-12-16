using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class LogbookPage : ContentPage
{
    private readonly DataStore _store;
    private string _filter = "Todos";

    public LogbookPage(DataStore store)
    {
        InitializeComponent();
        _store = store;
    }

    public LogbookPage() : this(MauiProgram.Services.GetRequiredService<DataStore>()) { }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Refresh();
    }

    private void Refresh()
    {
        UpdateFilterButtons();

        var items = new List<LogbookDisplayItem>();

        if (_filter is "Todos" or "Mantenimiento")
        {
            foreach (var r in _store.Records)
            {
                if (_filter == "Mantenimiento" && r.Tipo.Equals("Gasolina", StringComparison.OrdinalIgnoreCase))
                    continue;

                items.Add(new LogbookDisplayItem
                {
                    Titulo = r.Tipo,
                    Fecha = r.Fecha,
                    Subtitulo = string.IsNullOrWhiteSpace(r.Taller)
                        ? $"{r.Kilometraje:N0} km"
                        : $"{r.Kilometraje:N0} km  •  {r.Taller}",
                    Derecha = r.Costo > 0 ? $"${r.Costo:0.00}" : r.Categoria,
                    BarColor = r.Categoria == "Fluido" ? Color.FromArgb("#0F2A43") : Color.FromArgb("#1B9E6B"),
                    PartNombre = r.Tipo
                });
            }
        }

        if (_filter is "Todos" or "Gasolina")
        {
            foreach (var f in _store.FuelLoads)
            {
                items.Add(new LogbookDisplayItem
                {
                    Titulo = $"Carga de gasolina • {f.Litros:0.#} L",
                    Fecha = f.Fecha,
                    Subtitulo = $"{f.Kilometraje:N0} km  •  {f.NivelAntes} → {f.NivelDespues}",
                    Derecha = f.KmPorLitro > 0 ? $"{f.KmPorLitro:0.0} km/L" : "Tanque",
                    BarColor = Color.FromArgb("#FF6B35"),
                    PartNombre = null
                });
            }

            if (_filter == "Gasolina")
            {
                foreach (var r in _store.Records.Where(r => r.Tipo.Equals("Gasolina", StringComparison.OrdinalIgnoreCase)))
                {
                    items.Add(new LogbookDisplayItem
                    {
                        Titulo = r.Tipo,
                        Fecha = r.Fecha,
                        Subtitulo = $"{r.Kilometraje:N0} km",
                        Derecha = r.Costo > 0 ? $"${r.Costo:0.00}" : "Fluido",
                        BarColor = Color.FromArgb("#FF6B35"),
                        PartNombre = r.Tipo
                    });
                }
            }
        }

        RecordsView.ItemsSource = items.OrderByDescending(i => i.Fecha).ToList();
    }

    private void UpdateFilterButtons()
    {
        var activeBg = Color.FromArgb("#0F2A43");
        var activeText = Colors.White;
        var inactiveBg = Colors.White;
        var inactiveText = Color.FromArgb("#16232E");

        AllButton.BackgroundColor = _filter == "Todos" ? activeBg : inactiveBg;
        AllButton.TextColor = _filter == "Todos" ? activeText : inactiveText;

        MaintenanceButton.BackgroundColor = _filter == "Mantenimiento" ? activeBg : inactiveBg;
        MaintenanceButton.TextColor = _filter == "Mantenimiento" ? activeText : inactiveText;

        FuelButton.BackgroundColor = _filter == "Gasolina" ? activeBg : inactiveBg;
        FuelButton.TextColor = _filter == "Gasolina" ? activeText : inactiveText;
    }

    private void OnFilterClicked(object? sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is string filter)
        {
            _filter = filter;
            Refresh();
        }
    }

    private async void OnRecordSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is LogbookDisplayItem item)
        {
            RecordsView.SelectedItem = null;
            if (!string.IsNullOrEmpty(item.PartNombre))
            {
                var part = _store.Parts.FirstOrDefault(p => p.Nombre.Equals(item.PartNombre, StringComparison.OrdinalIgnoreCase));
                if (part is not null)
                {
                    _store.SelectedPart = part;
                    await Shell.Current.GoToAsync(nameof(PartDetailPage));
                    return;
                }
            }
            else
            {
                await Shell.Current.GoToAsync(nameof(ConsumptionPage));
            }
        }
    }

    private async void OnNewRecordClicked(object? sender, EventArgs e)
    {
        var action = await DisplayActionSheet("Nuevo registro", "Cancelar", null,
            "Registrar mantenimiento",
            "Registrar gasolina",
            "Ver consumo y diagnóstico");

        if (action == "Registrar mantenimiento")
        {
            _store.SelectedPart = null;
            await Shell.Current.GoToAsync(nameof(RegisterMaintenancePage));
        }
        else if (action == "Registrar gasolina")
        {
            await Shell.Current.GoToAsync(nameof(RegisterFuelPage));
        }
        else if (action == "Ver consumo y diagnóstico")
        {
            await Shell.Current.GoToAsync(nameof(ConsumptionPage));
        }
    }

    private sealed class LogbookDisplayItem
    {
        public string Titulo { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public string Subtitulo { get; set; } = string.Empty;
        public string Derecha { get; set; } = string.Empty;
        public Color BarColor { get; set; } = Colors.Green;
        public string? PartNombre { get; set; }
    }
}
