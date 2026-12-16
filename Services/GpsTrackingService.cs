using System.Text.Json;
using ControlMantenimientoAutomotriz.Models;
using Microsoft.Maui.Devices.Sensors;

namespace ControlMantenimientoAutomotriz.Services;

/// <summary>
/// Seguimiento de recorridos por GPS del celular.
/// Calcula la distancia acumulada entre lecturas de ubicación, registra la ruta
/// urbana para el mapa, detecta desplazamiento caminando (&lt; 12 km/h) para no
/// inflar el kilometraje y verifica si el servicio GPS del dispositivo está habilitado.
/// </summary>
public class GpsTrackingService
{
    private const double MinVehicleSpeedKmh = 12.0;
    private Location? _lastLocation;
    private bool _listening;
    private DateTime _startedAt;
    private DateTime? _pausedAt;
    private TimeSpan _pausedDuration;
    private readonly List<RoutePoint> _routePoints = new();

    public bool IsTracking { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsWalkingDetected { get; private set; }
    public bool IsGpsServiceEnabled { get; private set; } = true;
    public double TotalKm { get; private set; }
    public double LastTripKm { get; private set; }
    public int LastTripDurationMin { get; private set; }
    public Location? LastKnownLocation => _lastLocation;

    public TimeSpan ElapsedDuration =>
        !IsTracking && !IsPaused
            ? TimeSpan.Zero
            : ((_pausedAt ?? DateTime.Now) - _startedAt - _pausedDuration);

    public IReadOnlyList<RoutePoint> CurrentRoutePoints => _routePoints;

    public event EventHandler<double>? DistanceUpdated;
    public event EventHandler<bool>? MovementStateChanged;
    public event EventHandler<RoutePoint>? RoutePointAdded;

    public async Task<bool> CheckGpsServiceAvailabilityAsync()
    {
        try
        {
            var perm = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (perm != PermissionStatus.Granted)
            {
                IsGpsServiceEnabled = false;
                return false;
            }

#if ANDROID
            var context = Android.App.Application.Context;
            var lm = context.GetSystemService(Android.Content.Context.LocationService) as Android.Locations.LocationManager;
            if (lm is not null)
            {
                IsGpsServiceEnabled = OperatingSystem.IsAndroidVersionAtLeast(28)
                    ? lm.IsLocationEnabled
                    : lm.IsProviderEnabled(Android.Locations.LocationManager.GpsProvider) ||
                      lm.IsProviderEnabled(Android.Locations.LocationManager.NetworkProvider);
                return IsGpsServiceEnabled;
            }
#endif
            IsGpsServiceEnabled = true;
            return true;
        }
        catch
        {
            IsGpsServiceEnabled = false;
            return false;
        }
    }

    public async Task<Location?> GetCurrentLocationAsync()
    {
        try
        {
            var status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                IsGpsServiceEnabled = false;
                return null;
            }

            if (!await CheckGpsServiceAvailabilityAsync())
                return null;

            var loc = await Geolocation.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(8)));
            if (loc is not null)
            {
                _lastLocation = loc;
                IsGpsServiceEnabled = true;
            }
            return loc;
        }
        catch
        {
            IsGpsServiceEnabled = false;
            return null;
        }
    }

    public async Task<bool> StartTrackingAsync()
    {
        if (_listening)
        {
            ResumeTracking();
            return true;
        }

        try
        {
            var status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                IsGpsServiceEnabled = false;
                IsTracking = false;
                return false;
            }

            if (!await CheckGpsServiceAvailabilityAsync())
            {
                IsTracking = false;
                return false;
            }

            Geolocation.LocationChanged += OnLocationChanged;
            _startedAt = DateTime.Now;
            _pausedDuration = TimeSpan.Zero;
            TotalKm = 0;
            _lastLocation = null;
            _routePoints.Clear();
            SetWalkingDetected(false);

            await Geolocation.StartListeningForegroundAsync(
                new GeolocationListeningRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(5)));

            _listening = true;
            IsTracking = true;
            IsPaused = false;
            IsGpsServiceEnabled = true;

            var initial = await Geolocation.GetLastKnownLocationAsync();
            if (initial is not null)
            {
                _lastLocation = initial;
                AddRoutePoint(initial);
            }
            return true;
        }
        catch
        {
            IsTracking = false;
            IsGpsServiceEnabled = false;
            return false;
        }
    }

    public void PauseTracking()
    {
        if (!IsTracking) return;
        IsPaused = true;
        IsTracking = false;
        _pausedAt = DateTime.Now;
        _lastLocation = null;
        SetWalkingDetected(false);
    }

    public void ResumeTracking()
    {
        if (!_listening) return;
        if (_pausedAt.HasValue) _pausedDuration += DateTime.Now - _pausedAt.Value;
        _pausedAt = null;
        _lastLocation = null;
        IsPaused = false;
        IsTracking = true;
    }

    public (double Km, int DurationMin, string RutaJson) FinishTrip()
    {
        LastTripKm = TotalKm;
        var endedAt = _pausedAt ?? DateTime.Now;
        var paused = _pausedDuration;
        LastTripDurationMin = Math.Max(1, (int)Math.Round((endedAt - _startedAt - paused).TotalMinutes));
        var rutaJson = _routePoints.Count > 0 ? JsonSerializer.Serialize(_routePoints) : string.Empty;
        var result = (LastTripKm, LastTripDurationMin, rutaJson);
        _ = StopTrackingAsync();
        TotalKm = 0;
        _pausedAt = null;
        _routePoints.Clear();
        SetWalkingDetected(false);
        return result;
    }

    public Task StopTrackingAsync()
    {
        try
        {
            if (_listening)
            {
                Geolocation.LocationChanged -= OnLocationChanged;
                Geolocation.StopListeningForeground();
            }
        }
        catch
        {
            // Ignorar errores al detener el seguimiento.
        }
        finally
        {
            _listening = false;
            IsTracking = false;
            IsPaused = false;
            _lastLocation = null;
            SetWalkingDetected(false);
        }
        return Task.CompletedTask;
    }

    private void OnLocationChanged(object? sender, GeolocationLocationChangedEventArgs e)
    {
        if (IsPaused || e.Location is null)
            return;

        if (_lastLocation is null)
        {
            _lastLocation = e.Location;
            AddRoutePoint(e.Location);
            return;
        }

        var km = Location.CalculateDistance(_lastLocation, e.Location, DistanceUnits.Kilometers);
        var dtSeconds = Math.Max(1.0, (e.Location.Timestamp - _lastLocation.Timestamp).TotalSeconds);
        var speedKmh = e.Location.Speed.HasValue && e.Location.Speed.Value >= 0
            ? e.Location.Speed.Value * 3.6
            : km / (dtSeconds / 3600.0);

        if (km >= 0.003 && speedKmh > 0.8 && speedKmh < MinVehicleSpeedKmh)
        {
            // Desplazamiento caminando detectado: no sumar metros al vehículo.
            SetWalkingDetected(true);
            _lastLocation = e.Location;
            return;
        }

        if (km > 0 && km < 1 && speedKmh >= MinVehicleSpeedKmh)
        {
            SetWalkingDetected(false);
            TotalKm += km;
            AddRoutePoint(e.Location);
            DistanceUpdated?.Invoke(this, TotalKm);
        }
        else if (km <= 0.002)
        {
            SetWalkingDetected(false);
        }

        _lastLocation = e.Location;
    }

    private void AddRoutePoint(Location loc)
    {
        var pt = new RoutePoint
        {
            Lat = loc.Latitude,
            Lon = loc.Longitude,
            Timestamp = DateTime.Now
        };
        _routePoints.Add(pt);
        RoutePointAdded?.Invoke(this, pt);
    }

    private void SetWalkingDetected(bool walking)
    {
        if (IsWalkingDetected == walking) return;
        IsWalkingDetected = walking;
        MovementStateChanged?.Invoke(this, walking);
    }
}
