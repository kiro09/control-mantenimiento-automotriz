using System.Globalization;
using System.Text.Json;
using ControlMantenimientoAutomotriz.Models;
using ControlMantenimientoAutomotriz.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMantenimientoAutomotriz.Views;

public partial class TripsPage : ContentPage
{
    private readonly DataStore _store;
    private readonly GpsTrackingService _gps;
    private string _selectedPeriod = "Semana"; // Semana | Mes
    private IDispatcherTimer? _timer;
    private TripRecord? _selectedTripOnMap;

    public TripsPage(DataStore store, GpsTrackingService gps)
    {
        InitializeComponent();
        _store = store;
        _gps = gps;
        _gps.DistanceUpdated += (_, _) => MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateTodayMetrics();
            RenderMap();
        });
        _gps.MovementStateChanged += (_, walking) => MainThread.BeginInvokeOnMainThread(() => UpdateMovementCard(walking));
    }

    public TripsPage() : this(
        MauiProgram.Services.GetRequiredService<DataStore>(),
        MauiProgram.Services.GetRequiredService<GpsTrackingService>()) { }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _gps.CheckGpsServiceAvailabilityAsync();
        RefreshAll();
        StartUiTimer();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timer?.Stop();
    }

    private void StartUiTimer()
    {
        if (_timer is null)
        {
            _timer = Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (_, _) =>
            {
                if (_gps.IsTracking)
                    UpdateTodayMetrics();
            };
        }
        if (!_timer.IsRunning)
            _timer.Start();
    }

    private void RefreshAll()
    {
        UpdateTodayMetrics();
        SemanaLabel.Text = $"{_store.KmRecorridosSemana:0.#} km";
        MesLabel.Text = $"{_store.KmRecorridosMes:0.#} km";
        UpdatePeriodHistory();
        UpdateGpsStatusUi();
        UpdateMovementCard(_gps.IsWalkingDetected);
        RenderMap();
    }

    private void UpdateTodayMetrics()
    {
        var todayTrips = _store.Trips.Where(t => t.Fecha.Date == DateTime.Today).ToList();
        var totalKm = _store.KmRecorridosHoy + (_gps.IsTracking || _gps.IsPaused ? _gps.TotalKm : 0);
        var totalMin = todayTrips.Sum(t => t.DuracionMin) +
                       (_gps.IsTracking || _gps.IsPaused ? (int)Math.Round(_gps.ElapsedDuration.TotalMinutes) : 0);
        HoyLabel.Text = $"{totalKm:0.#} km  •  {totalMin / 60} h {totalMin % 60:00} min";
    }

    private void UpdatePeriodHistory()
    {
        var primary = Color.FromArgb("#0F2A43");
        var border = Color.FromArgb("#E3E8EC");
        var activeBg = Color.FromArgb("#EEF3F8");

        if (_selectedPeriod == "Semana")
        {
            WeekCard.Stroke = primary;
            WeekCard.StrokeThickness = 2;
            WeekCard.BackgroundColor = activeBg;
            MonthCard.Stroke = border;
            MonthCard.StrokeThickness = 1;
            MonthCard.BackgroundColor = Colors.White;

            var start = DataStore.StartOfWeekMonday(DateTime.Today);
            HistoryHeaderLabel.Text = $"Historial de esta semana (desde {start:dd MMM})";
            TripsView.ItemsSource = _store.Trips
                .Where(t => t.Fecha.Date >= start)
                .OrderByDescending(t => t.Fecha)
                .ToList();
        }
        else
        {
            MonthCard.Stroke = primary;
            MonthCard.StrokeThickness = 2;
            MonthCard.BackgroundColor = activeBg;
            WeekCard.Stroke = border;
            WeekCard.StrokeThickness = 1;
            WeekCard.BackgroundColor = Colors.White;

            var start = DataStore.StartOfCurrentMonth();
            HistoryHeaderLabel.Text = $"Historial de este mes (desde {start:dd MMM})";
            TripsView.ItemsSource = _store.Trips
                .Where(t => t.Fecha.Date >= start)
                .OrderByDescending(t => t.Fecha)
                .ToList();
        }
    }

    private void UpdateGpsStatusUi()
    {
        if (!_gps.IsGpsServiceEnabled || (!_gps.IsTracking && !_gps.IsPaused))
        {
            PauseButton.Text = "▶  Iniciar seguimiento";
            GpsLabel.Text = "○  GPS detenido";
            GpsLabel.TextColor = Color.FromArgb("#FCA5A5");
        }
        else if (_gps.IsPaused)
        {
            PauseButton.Text = "▶  Reanudar seguimiento";
            GpsLabel.Text = "○  GPS en pausa";
            GpsLabel.TextColor = Color.FromArgb("#FCD34D");
        }
        else
        {
            PauseButton.Text = "⏸  Pausar seguimiento";
            GpsLabel.Text = "●  GPS activo";
            GpsLabel.TextColor = Color.FromArgb("#7ED491");
        }
    }

    private void UpdateMovementCard(bool walking)
    {
        if (walking)
        {
            MovementCard.BackgroundColor = Color.FromArgb("#DCFCE7");
            MovementCard.Stroke = Color.FromArgb("#16A34A");
            MovementTitleLabel.Text = "Detección de desplazamiento • Caminando";
            MovementTitleLabel.TextColor = Color.FromArgb("#15803D");
            MovementDetailLabel.Text = "Se detectó desplazamiento caminando: no se suma kilometraje.";
            MovementDetailLabel.TextColor = Color.FromArgb("#166534");
        }
        else
        {
            MovementCard.BackgroundColor = Colors.White;
            MovementCard.Stroke = Color.FromArgb("#E3E8EC");
            MovementTitleLabel.Text = "Detección de desplazamiento";
            MovementTitleLabel.TextColor = Color.FromArgb("#16232E");
            MovementDetailLabel.Text = "Si caminas, no se suma kilometraje.";
            MovementDetailLabel.TextColor = Color.FromArgb("#6B7A88");
        }
    }

    private void RenderMap()
    {
        var points = GetPointsForMap();
        var coordsJs = string.Join(",",
            points.Select(p => $"[{p.Lat.ToString(CultureInfo.InvariantCulture)},{p.Lon.ToString(CultureInfo.InvariantCulture)}]"));
        var centerLat = points.Count > 0 ? points[^1].Lat.ToString(CultureInfo.InvariantCulture) : "28.7001";
        var centerLon = points.Count > 0 ? points[^1].Lon.ToString(CultureInfo.InvariantCulture) : "-100.5235";

        var html = $$"""
<!DOCTYPE html>
<html>
<head>
<meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no" />
<link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css" />
<style>
  html, body, #map { margin: 0; padding: 0; width: 100%; height: 100%; background: #0F2A43; font-family: sans-serif; }
  .fallback { color: #C7D3DD; display: flex; flex-direction: column; align-items: center; justify-content: center; height: 100%; padding: 12px; text-align: center; }
</style>
</head>
<body>
<div id="map"></div>
<script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
<script>
(function() {
  var pts = [{{coordsJs}}];
  if (typeof L === 'undefined') {
    var el = document.getElementById('map');
    el.innerHTML = '<div class="fallback"><div><strong>Ruta urbana registrada</strong><br/>' + pts.length + ' puntos GPS</div></div>';
    return;
  }
  var map = L.map('map', { zoomControl: false, attributionControl: false }).setView([{{centerLat}}, {{centerLon}}], 13);
  L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', { maxZoom: 18 }).addTo(map);
  if (pts.length >= 2) {
    var poly = L.polyline(pts, { color: '#FF6B35', weight: 5 }).addTo(map);
    L.circleMarker(pts[0], { radius: 6, color: '#1B9E6B', fillOpacity: 1 }).addTo(map);
    L.circleMarker(pts[pts.length - 1], { radius: 7, color: '#0F2A43', fillColor: '#FF6B35', fillOpacity: 1 }).addTo(map);
    map.fitBounds(poly.getBounds(), { padding: [22, 22] });
  } else if (pts.length === 1) {
    L.circleMarker(pts[0], { radius: 7, color: '#FF6B35', fillOpacity: 1 }).addTo(map);
  }
})();
</script>
</body>
</html>
""";
        MapWebView.Source = new HtmlWebViewSource { Html = html };
    }

    private List<RoutePoint> GetPointsForMap()
    {
        if (_gps.IsTracking && _gps.CurrentRoutePoints.Count > 0)
            return _gps.CurrentRoutePoints.ToList();

        if (_selectedTripOnMap is not null && !string.IsNullOrWhiteSpace(_selectedTripOnMap.RutaJson))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<List<RoutePoint>>(_selectedTripOnMap.RutaJson);
                if (parsed is { Count: > 0 }) return parsed;
            }
            catch { }
        }

        var latestTripWithRoute = _store.Trips
            .OrderByDescending(t => t.Fecha)
            .FirstOrDefault(t => !string.IsNullOrWhiteSpace(t.RutaJson));

        if (latestTripWithRoute is not null)
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<List<RoutePoint>>(latestTripWithRoute.RutaJson);
                if (parsed is { Count: > 0 }) return parsed;
            }
            catch { }
        }

        if (_gps.LastKnownLocation is not null)
        {
            return new List<RoutePoint>
            {
                new() { Lat = _gps.LastKnownLocation.Latitude, Lon = _gps.LastKnownLocation.Longitude }
            };
        }

        return new List<RoutePoint>();
    }

    private void OnWeekCardTapped(object? sender, EventArgs e)
    {
        _selectedPeriod = "Semana";
        UpdatePeriodHistory();
    }

    private void OnMonthCardTapped(object? sender, EventArgs e)
    {
        _selectedPeriod = "Mes";
        UpdatePeriodHistory();
    }

    private void OnTripSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is TripRecord trip)
        {
            _selectedTripOnMap = trip;
            TripsView.SelectedItem = null;
            RenderMap();
        }
    }

    private async void OnPauseClicked(object? sender, EventArgs e)
    {
        if (!_gps.IsTracking && !_gps.IsPaused)
        {
            var started = await _gps.StartTrackingAsync();
            if (!started)
            {
                await DisplayAlert("GPS detenido", "Habilita el servicio de ubicación y el permiso GPS en tu dispositivo para iniciar el seguimiento.", "OK");
            }
            else if (_store.IsDemoData)
            {
                _store.ReplaceDemoWithRealData();
                await _store.SaveAsync();
            }
        }
        else if (_gps.IsPaused)
        {
            _gps.ResumeTracking();
        }
        else
        {
            _gps.PauseTracking();
        }
        RefreshAll();
    }

    private async void OnFinishTripClicked(object? sender, EventArgs e)
    {
        if (!_gps.IsTracking && !_gps.IsPaused)
        {
            await DisplayAlert("Sin recorrido activo", "Inicia el seguimiento antes de finalizar un recorrido.", "OK");
            return;
        }

        var trip = _gps.FinishTrip();
        if (trip.Km <= 0)
        {
            await DisplayAlert("Sin distancia de vehículo", "No se registró desplazamiento vehicular válido en este recorrido.", "OK");
            RefreshAll();
            return;
        }

        var newTrip = new TripRecord
        {
            VehicleId = _store.Vehicle.Id,
            Fecha = DateTime.Now,
            Km = trip.Km,
            DuracionMin = trip.DurationMin,
            GpsActivo = true,
            RutaJson = trip.RutaJson
        };
        _store.Trips.Insert(0, newTrip);
        _selectedTripOnMap = newTrip;
        _store.Vehicle.KilometrajeActual += trip.Km;
        _store.IsDemoData = false;
        await _store.RecalculatePartLifeAsync(notify: true);
        await _store.SaveAsync();
        RefreshAll();
    }
}
