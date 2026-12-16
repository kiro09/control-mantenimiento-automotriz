using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ControlMantenimientoAutomotriz.Models;
using SQLite;

namespace ControlMantenimientoAutomotriz.Services;

public sealed class PendingRegistrationData
{
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string IdentificacionPersonal { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Almacén local SQLite multiusuario y multivehículo con persistencia de sesión local.
/// </summary>
public class DataStore
{
    private const string LegacyFileName = "datos.json";
    private const string ActiveUserIdKey = "ActiveUserId";
    private const int CurrentSchemaVersion = 2;

    private readonly SQLiteAsyncConnection _database;
    private readonly NotificationService _notifications;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private bool _initialized;

    public UserAccount? CurrentUser { get; private set; }
    public Vehicle Vehicle { get; set; } = new();
    public ObservableCollection<Vehicle> UserVehicles { get; } = new();
    public bool IsDemoData { get; set; }
    public PendingRegistrationData? PendingRegistration { get; set; }

    public ObservableCollection<PartStatus> Parts { get; } = new();
    public ObservableCollection<MaintenanceRecord> Records { get; } = new();
    public ObservableCollection<FuelLoad> FuelLoads { get; } = new();
    public ObservableCollection<AlertItem> Alerts { get; } = new();
    public ObservableCollection<TripRecord> Trips { get; } = new();
    public PartStatus? SelectedPart { get; set; }

    public static DateTime StartOfWeekMonday(DateTime date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.Date.AddDays(-diff);
    }

    public static DateTime StartOfCurrentMonth() => new(DateTime.Today.Year, DateTime.Today.Month, 1);

    public double KmRecorridosHoy => Trips.Where(t => t.Fecha.Date == DateTime.Today).Sum(t => t.Km);
    public double KmRecorridosSemana => Trips.Where(t => t.Fecha.Date >= StartOfWeekMonday(DateTime.Today)).Sum(t => t.Km);
    public double KmRecorridosMes => Trips.Where(t => t.Fecha.Date >= StartOfCurrentMonth()).Sum(t => t.Km);

    public double LatestRegisteredKm => Math.Max(
        Vehicle.KilometrajeActual,
        Math.Max(
            Records.Select(r => r.Kilometraje).DefaultIfEmpty(0).Max(),
            FuelLoads.Select(f => f.Kilometraje).DefaultIfEmpty(0).Max()));

    public DataStore(NotificationService notifications)
    {
        _notifications = notifications;
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "mantenimiento.db3");
        _database = new SQLiteAsyncConnection(dbPath);
    }

    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        await _gate.WaitAsync();
        try
        {
            if (_initialized) return;

            await _database.CreateTableAsync<StoreMetadata>();
            var meta = await _database.Table<StoreMetadata>().FirstOrDefaultAsync();
            var needsV2Migration = meta is null || meta.SchemaVersion < CurrentSchemaVersion;

            if (needsV2Migration)
            {
                await MigrateOrCreateV2TablesAsync(meta);
            }
            else
            {
                await CreateTablesAsync();
            }

            var userCount = await _database.Table<UserAccount>().CountAsync();
            if (userCount == 0)
            {
                await SeedDemoAccountAsync();
            }

            _initialized = true;
        }
        finally { _gate.Release(); }
    }

    private async Task CreateTablesAsync()
    {
        await _database.CreateTableAsync<UserAccount>();
        await _database.CreateTableAsync<Vehicle>();
        await _database.CreateTableAsync<PartStatus>();
        await _database.CreateTableAsync<MaintenanceRecord>();
        await _database.CreateTableAsync<FuelLoad>();
        await _database.CreateTableAsync<AlertItem>();
        await _database.CreateTableAsync<TripRecord>();
        await _database.CreateTableAsync<StoreMetadata>();
    }

    private async Task MigrateOrCreateV2TablesAsync(StoreMetadata? oldMeta)
    {
        // Respaldar datos v1 si existen y son reales antes de recrear esquema v2.
        Vehicle? legacyVehicle = null;
        List<PartStatus> legacyParts = new();
        List<MaintenanceRecord> legacyRecords = new();
        List<FuelLoad> legacyFuel = new();
        List<AlertItem> legacyAlerts = new();
        List<TripRecord> legacyTrips = new();
        var wasDemo = oldMeta?.IsDemoData ?? true;

        try
        {
            var existingTables = await _database.QueryAsync<TableNameRow>(
                "SELECT name AS Name FROM sqlite_master WHERE type='table'");
            var names = existingTables.Select(t => t.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (names.Contains(nameof(Vehicle)) && !wasDemo)
            {
                legacyVehicle = await _database.Table<Vehicle>().FirstOrDefaultAsync();
                if (names.Contains(nameof(MaintenanceRecord))) legacyRecords = await _database.Table<MaintenanceRecord>().ToListAsync();
                if (names.Contains(nameof(FuelLoad))) legacyFuel = await _database.Table<FuelLoad>().ToListAsync();
                if (names.Contains(nameof(AlertItem))) legacyAlerts = await _database.Table<AlertItem>().ToListAsync();
                if (names.Contains(nameof(TripRecord))) legacyTrips = await _database.Table<TripRecord>().ToListAsync();
                if (names.Contains(nameof(PartStatus))) legacyParts = await _database.Table<PartStatus>().ToListAsync();
            }
        }
        catch
        {
            legacyVehicle = null;
        }

        // Recrear tablas limpias con el esquema v2 (PK autoincrement en UserAccount, Vehicle y PartStatus).
        await _database.DropTableAsync<PartStatus>();
        await _database.DropTableAsync<Vehicle>();
        await _database.DropTableAsync<MaintenanceRecord>();
        await _database.DropTableAsync<FuelLoad>();
        await _database.DropTableAsync<AlertItem>();
        await _database.DropTableAsync<TripRecord>();
        await _database.DropTableAsync<UserAccount>();
        await CreateTablesAsync();

        // Importar legacy JSON si existía.
        if (legacyVehicle is null)
        {
            var legacyPath = Path.Combine(FileSystem.AppDataDirectory, LegacyFileName);
            if (File.Exists(legacyPath))
            {
                try
                {
                    var legacy = JsonSerializer.Deserialize<StoreData>(await File.ReadAllTextAsync(legacyPath), JsonOptions);
                    if (legacy?.Vehicle is not null && !legacy.IsDemoData && legacy.Vehicle.Vin != "3N1CN7AP5NL123456")
                    {
                        legacyVehicle = legacy.Vehicle;
                        legacyParts = legacy.Parts ?? new();
                        legacyRecords = legacy.Records ?? new();
                        legacyFuel = legacy.FuelLoads ?? new();
                        legacyAlerts = legacy.Alerts ?? new();
                        legacyTrips = legacy.Trips ?? new();
                    }
                }
                catch { }
            }
        }

        await SeedDemoAccountAsync();

        if (legacyVehicle is not null && !string.IsNullOrWhiteSpace(legacyVehicle.Marca))
        {
            var migratedUser = new UserAccount
            {
                NombreCompleto = "Usuario local",
                Correo = "usuario@local.app",
                IdentificacionPersonal = "LOCAL-001",
                PasswordHash = HashPassword("123456")
            };
            await _database.InsertAsync(migratedUser);

            legacyVehicle.Id = 0;
            legacyVehicle.UsuarioId = migratedUser.Id;
            legacyVehicle.EsVehiculoActivo = true;
            var entry = VehicleCatalog.Find(legacyVehicle.Marca, legacyVehicle.Modelo);
            if (entry is not null)
            {
                legacyVehicle.CatalogoId = entry.Id;
                if (legacyVehicle.ConsumoIdealKmL <= 0) legacyVehicle.ConsumoIdealKmL = entry.ConsumoGasolinaIdealKmL;
                legacyVehicle.CapacidadTanqueLitros = entry.CapacidadTanqueLitros;
            }
            await _database.InsertAsync(legacyVehicle);

            foreach (var p in legacyParts) { p.Id = 0; p.VehicleId = legacyVehicle.Id; }
            foreach (var r in legacyRecords) r.VehicleId = legacyVehicle.Id;
            foreach (var f in legacyFuel) f.VehicleId = legacyVehicle.Id;
            foreach (var a in legacyAlerts) a.VehicleId = legacyVehicle.Id;
            foreach (var t in legacyTrips) t.VehicleId = legacyVehicle.Id;

            if (legacyParts.Count == 0)
                legacyParts.AddRange(CreateDefaultParts(legacyVehicle, entry));

            await _database.InsertAllAsync(legacyParts);
            await _database.InsertAllAsync(legacyRecords);
            await _database.InsertAllAsync(legacyFuel);
            await _database.InsertAllAsync(legacyAlerts);
            await _database.InsertAllAsync(legacyTrips);
        }

        await _database.InsertOrReplaceAsync(new StoreMetadata
        {
            Id = 1,
            IsDemoData = false,
            SchemaVersion = CurrentSchemaVersion
        });
    }

    private async Task SeedDemoAccountAsync()
    {
        var demoUser = new UserAccount
        {
            NombreCompleto = "Usuario de demostración",
            Correo = "juan@ejemplo.com",
            IdentificacionPersonal = "DEMO-JP-001",
            PasswordHash = HashPassword("demo1234")
        };
        await _database.InsertAsync(demoUser);

        var entry = VehicleCatalog.Find("Nissan", "Versa")!;
        var demoVehicle = new Vehicle
        {
            UsuarioId = demoUser.Id,
            CatalogoId = entry.Id,
            Marca = "Nissan",
            Modelo = "Versa",
            Año = 2022,
            Vin = "3N1CN7AP5NL123456",
            KilometrajeActual = 48250,
            ConsumoIdealKmL = entry.ConsumoGasolinaIdealKmL,
            CapacidadTanqueLitros = entry.CapacidadTanqueLitros,
            EsVehiculoActivo = true
        };
        await _database.InsertAsync(demoVehicle);

        var vid = demoVehicle.Id;
        var demoParts = new List<PartStatus>
        {
            new() { VehicleId = vid, Nombre = "Bujías", Categoria = "Pieza", KmVidaUtilIdeal = 15000, UltimoCambio = DateTime.Today.AddMonths(-6), KmUltimoCambio = 34450 },
            new() { VehicleId = vid, Nombre = "Aceite de motor", Categoria = "Fluido", KmVidaUtilIdeal = 10000, UltimoCambio = DateTime.Today.AddMonths(-4), KmUltimoCambio = 42050 },
            new() { VehicleId = vid, Nombre = "Anticongelante", Categoria = "Fluido", KmVidaUtilIdeal = 40000, UltimoCambio = DateTime.Today.AddMonths(-8), KmUltimoCambio = 10450, ConsumoAnormal = true },
            new() { VehicleId = vid, Nombre = "Filtro de aire", Categoria = "Pieza", KmVidaUtilIdeal = 15000, UltimoCambio = DateTime.Today.AddMonths(-3), KmUltimoCambio = 37750 }
        };
        await _database.InsertAllAsync(demoParts);

        var demoRecords = new List<MaintenanceRecord>
        {
            new() { VehicleId = vid, Tipo = "Bujías", Categoria = "Pieza", Fecha = DateTime.Today.AddMonths(-6), Kilometraje = 34450, Costo = 450, Taller = "Taller López" },
            new() { VehicleId = vid, Tipo = "Aceite de motor", Categoria = "Fluido", Fecha = DateTime.Today.AddMonths(-4), Kilometraje = 42050, Costo = 680, Taller = "Taller López" },
            new() { VehicleId = vid, Tipo = "Anticongelante", Categoria = "Fluido", Fecha = DateTime.Today.AddMonths(-8), Kilometraje = 10450, Costo = 120, Taller = "Taller López" }
        };
        await _database.InsertAllAsync(demoRecords);

        var demoFuel = new List<FuelLoad>
        {
            new() { VehicleId = vid, Fecha = DateTime.Today.AddDays(-6), Litros = 8, NivelAntes = "1/4 de tanque", NivelDespues = "Lleno", Kilometraje = 48100, KmPorLitro = 0 },
            new() { VehicleId = vid, Fecha = DateTime.Today, Litros = 8, NivelAntes = "1/4 de tanque", NivelDespues = "Lleno", Kilometraje = 48250, KmPorLitro = 18.8 }
        };
        await _database.InsertAllAsync(demoFuel);

        var demoAlerts = new List<AlertItem>
        {
            new() { VehicleId = vid, Titulo = "Bujías por agotarse", Descripcion = "Quedan 1,200 km de vida útil. Se recomienda cambiarlas pronto.", Nivel = "Advertencia", Fecha = DateTime.Today.AddHours(-1) },
            new() { VehicleId = vid, Titulo = "Consumo anormal de anticongelante", Descripcion = "Recargas más frecuentes de lo normal. Revisa mangueras y radiador.", Nivel = "Alerta", Fecha = DateTime.Today.AddDays(-1) },
            new() { VehicleId = vid, Titulo = "Calibración de kilometraje", Descripcion = "Ingresa el kilometraje del tablero para mantener el seguimiento exacto.", Nivel = "Info", Fecha = DateTime.Today.AddDays(-2) }
        };
        await _database.InsertAllAsync(demoAlerts);

        // Ruta urbana de ejemplo (Piedras Negras, Coah.) para visualizar recorrido en mapa.
        var sampleRoute = JsonSerializer.Serialize(new List<RoutePoint>
        {
            new() { Lat = 28.7001, Lon = -100.5235, Timestamp = DateTime.Today.AddHours(8) },
            new() { Lat = 28.7045, Lon = -100.5312, Timestamp = DateTime.Today.AddHours(8).AddMinutes(8) },
            new() { Lat = 28.7112, Lon = -100.5408, Timestamp = DateTime.Today.AddHours(8).AddMinutes(18) },
            new() { Lat = 28.7186, Lon = -100.5490, Timestamp = DateTime.Today.AddHours(8).AddMinutes(28) },
            new() { Lat = 28.7244, Lon = -100.5562, Timestamp = DateTime.Today.AddHours(8).AddMinutes(40) }
        });

        var demoTrips = new List<TripRecord>
        {
            new() { VehicleId = vid, Fecha = DateTime.Today, Km = 32, DuracionMin = 65, GpsActivo = true, RutaJson = sampleRoute },
            new() { VehicleId = vid, Fecha = DateTime.Today.AddDays(-1), Km = 48, DuracionMin = 80, GpsActivo = true, RutaJson = sampleRoute },
            new() { VehicleId = vid, Fecha = DateTime.Today.AddDays(-2), Km = 41, DuracionMin = 70, GpsActivo = true, RutaJson = sampleRoute }
        };
        await _database.InsertAllAsync(demoTrips);
    }

    public async Task<bool> TryRestoreSessionAsync()
    {
        await InitializeAsync();
        var activeUserId = Preferences.Get(ActiveUserIdKey, 0);
        if (activeUserId <= 0)
            return false;

        var user = await _database.Table<UserAccount>().FirstOrDefaultAsync(u => u.Id == activeUserId);
        if (user is null || user.CuentaSuspendida)
        {
            Preferences.Remove(ActiveUserIdKey);
            return false;
        }

        await LoadUserContextAsync(user);
        return Vehicle.Id > 0;
    }

    public async Task<(bool Ok, string? Error, bool NeedsVehicle)> LoginAsync(string email, string password)
    {
        await InitializeAsync();
        var normalized = email.Trim().ToLowerInvariant();
        var users = await _database.Table<UserAccount>().ToListAsync();
        var user = users.FirstOrDefault(u => u.Correo.Trim().Equals(normalized, StringComparison.OrdinalIgnoreCase));
        if (user is null)
            return (false, "No existe una cuenta registrada con ese correo.", false);

        if (user.CuentaSuspendida)
            return (false, "Esta cuenta fue suspendida por reporte de manipulación.", false);

        if (!string.Equals(user.PasswordHash, HashPassword(password), StringComparison.Ordinal))
            return (false, "La contraseña no coincide con el correo registrado.", false);

        Preferences.Set(ActiveUserIdKey, user.Id);
        await LoadUserContextAsync(user);
        return (true, null, Vehicle.Id <= 0);
    }

    public async Task<(bool Ok, string? Error)> ResetPasswordAsync(string email, string personalId, string newPassword)
    {
        await InitializeAsync();
        var normalized = email.Trim().ToLowerInvariant();
        var users = await _database.Table<UserAccount>().ToListAsync();
        var user = users.FirstOrDefault(u => u.Correo.Trim().Equals(normalized, StringComparison.OrdinalIgnoreCase));
        if (user is null)
            return (false, "No encontramos una cuenta con ese correo.");

        if (!string.Equals(user.IdentificacionPersonal.Trim(), personalId.Trim(), StringComparison.OrdinalIgnoreCase))
            return (false, "La identificación personal no coincide con la cuenta.");

        user.PasswordHash = HashPassword(newPassword);
        await _database.UpdateAsync(user);
        return (true, null);
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        await InitializeAsync();
        var normalized = email.Trim();
        var users = await _database.Table<UserAccount>().ToListAsync();
        return users.Any(u => u.Correo.Trim().Equals(normalized, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<(bool Ok, string? Error)> RegisterAccountAndVehicleAsync(
        PendingRegistrationData accountData,
        Vehicle newVehicle,
        VehicleCatalogEntry? catalogEntry)
    {
        await InitializeAsync();
        if (await EmailExistsAsync(accountData.Correo))
            return (false, "Ya existe una cuenta registrada con ese correo.");

        var user = new UserAccount
        {
            NombreCompleto = accountData.NombreCompleto.Trim(),
            Correo = accountData.Correo.Trim().ToLowerInvariant(),
            IdentificacionPersonal = accountData.IdentificacionPersonal.Trim().ToUpperInvariant(),
            PasswordHash = HashPassword(accountData.Password)
        };
        await _database.InsertAsync(user);

        newVehicle.Id = 0;
        newVehicle.UsuarioId = user.Id;
        newVehicle.EsVehiculoActivo = true;
        if (catalogEntry is not null)
        {
            newVehicle.CatalogoId = catalogEntry.Id;
            newVehicle.ConsumoIdealKmL = catalogEntry.ConsumoGasolinaIdealKmL;
            newVehicle.CapacidadTanqueLitros = catalogEntry.CapacidadTanqueLitros;
        }
        await _database.InsertAsync(newVehicle);

        var defaultParts = CreateDefaultParts(newVehicle, catalogEntry);
        await _database.InsertAllAsync(defaultParts);

        PendingRegistration = null;
        Preferences.Set(ActiveUserIdKey, user.Id);
        await LoadUserContextAsync(user);
        return (true, null);
    }

    public async Task AddVehicleToCurrentUserAsync(Vehicle newVehicle, VehicleCatalogEntry? catalogEntry)
    {
        if (CurrentUser is null)
            throw new InvalidOperationException("No hay una sesión activa.");

        var existingVehicles = await _database.Table<Vehicle>().Where(v => v.UsuarioId == CurrentUser.Id).ToListAsync();
        foreach (var v in existingVehicles)
        {
            v.EsVehiculoActivo = false;
            await _database.UpdateAsync(v);
        }

        newVehicle.Id = 0;
        newVehicle.UsuarioId = CurrentUser.Id;
        newVehicle.EsVehiculoActivo = true;
        if (catalogEntry is not null)
        {
            newVehicle.CatalogoId = catalogEntry.Id;
            newVehicle.ConsumoIdealKmL = catalogEntry.ConsumoGasolinaIdealKmL;
            newVehicle.CapacidadTanqueLitros = catalogEntry.CapacidadTanqueLitros;
        }
        await _database.InsertAsync(newVehicle);

        var defaultParts = CreateDefaultParts(newVehicle, catalogEntry);
        await _database.InsertAllAsync(defaultParts);

        await LoadUserContextAsync(CurrentUser);
    }

    public async Task UpdateActiveVehicleAsync(Vehicle updated, VehicleCatalogEntry? catalogEntry)
    {
        Vehicle.Marca = updated.Marca;
        Vehicle.Modelo = updated.Modelo;
        Vehicle.Año = updated.Año;
        Vehicle.Vin = updated.Vin;
        Vehicle.KilometrajeActual = updated.KilometrajeActual;
        if (catalogEntry is not null)
        {
            Vehicle.CatalogoId = catalogEntry.Id;
            Vehicle.ConsumoIdealKmL = catalogEntry.ConsumoGasolinaIdealKmL;
            Vehicle.CapacidadTanqueLitros = catalogEntry.CapacidadTanqueLitros;
        }
        IsDemoData = false;
        await RecalculatePartLifeAsync(notify: true);
        await SaveAsync();
        if (CurrentUser is not null)
            await RefreshUserVehiclesAsync(CurrentUser.Id);
    }

    public async Task SwitchActiveVehicleAsync(int vehicleId)
    {
        if (CurrentUser is null) return;
        var vehicles = await _database.Table<Vehicle>().Where(v => v.UsuarioId == CurrentUser.Id).ToListAsync();
        foreach (var v in vehicles)
        {
            v.EsVehiculoActivo = v.Id == vehicleId;
            await _database.UpdateAsync(v);
        }
        await LoadUserContextAsync(CurrentUser);
    }

    public async Task<(bool Ok, string Message)> TransferActiveVehicleAsync(string newOwnerEmail)
    {
        if (CurrentUser is null || Vehicle.Id <= 0)
            return (false, "No hay vehículo activo para transferir.");

        var normalized = newOwnerEmail.Trim().ToLowerInvariant();
        if (normalized == CurrentUser.Correo.Trim().ToLowerInvariant())
            return (false, "El correo del nuevo dueño no puede ser tu mismo correo.");

        var users = await _database.Table<UserAccount>().ToListAsync();
        var targetUser = users.FirstOrDefault(u => u.Correo.Trim().Equals(normalized, StringComparison.OrdinalIgnoreCase));
        if (targetUser is null)
            return (false, $"No hay ninguna cuenta local registrada con el correo {newOwnerEmail}. El comprador debe crear su cuenta primero.");

        if (targetUser.CuentaSuspendida)
            return (false, "La cuenta destino se encuentra suspendida.");

        // Desactivar vehículos actuales del comprador y activar el transferido.
        var targetVehicles = await _database.Table<Vehicle>().Where(v => v.UsuarioId == targetUser.Id).ToListAsync();
        foreach (var tv in targetVehicles)
        {
            tv.EsVehiculoActivo = false;
            await _database.UpdateAsync(tv);
        }

        var transferredId = Vehicle.Id;
        Vehicle.UsuarioId = targetUser.Id;
        Vehicle.EsVehiculoActivo = true;
        await _database.UpdateAsync(Vehicle);

        // Si el vendedor tiene otro vehículo, activarlo; si no, limpiar contexto actual.
        var remaining = await _database.Table<Vehicle>().Where(v => v.UsuarioId == CurrentUser.Id && v.Id != transferredId).ToListAsync();
        if (remaining.Count > 0)
        {
            remaining[0].EsVehiculoActivo = true;
            await _database.UpdateAsync(remaining[0]);
        }

        await LoadUserContextAsync(CurrentUser);
        return (true, $"Vehículo e historial transferidos a {targetUser.NombreCompleto} ({targetUser.Correo}).");
    }

    public void Logout()
    {
        Preferences.Remove(ActiveUserIdKey);
        CurrentUser = null;
        Vehicle = new Vehicle();
        UserVehicles.Clear();
        Parts.Clear();
        Records.Clear();
        FuelLoads.Clear();
        Alerts.Clear();
        Trips.Clear();
        SelectedPart = null;
        IsDemoData = false;
        _notifications.ResetSessionDedupe();
    }

    private async Task LoadUserContextAsync(UserAccount user)
    {
        CurrentUser = user;
        IsDemoData = user.Correo.Equals("x@ejemplo.com", StringComparison.OrdinalIgnoreCase);

        await RefreshUserVehiclesAsync(user.Id);
        var active = UserVehicles.FirstOrDefault(v => v.EsVehiculoActivo) ?? UserVehicles.FirstOrDefault();
        if (active is null)
        {
            Vehicle = new Vehicle { UsuarioId = user.Id };
            Parts.Clear(); Records.Clear(); FuelLoads.Clear(); Alerts.Clear(); Trips.Clear();
            return;
        }

        Vehicle = active;
        var vid = active.Id;
        Replace(Parts, await _database.Table<PartStatus>().Where(p => p.VehicleId == vid).ToListAsync());
        Replace(Records, await _database.Table<MaintenanceRecord>().Where(r => r.VehicleId == vid).ToListAsync());
        Replace(FuelLoads, await _database.Table<FuelLoad>().Where(f => f.VehicleId == vid).ToListAsync());
        Replace(Alerts, await _database.Table<AlertItem>().Where(a => a.VehicleId == vid).ToListAsync());
        Replace(Trips, await _database.Table<TripRecord>().Where(t => t.VehicleId == vid).ToListAsync());

        await RecalculatePartLifeAsync(notify: true);
        await SaveAsync();
    }

    private async Task RefreshUserVehiclesAsync(int userId)
    {
        var vehicles = await _database.Table<Vehicle>().Where(v => v.UsuarioId == userId).ToListAsync();
        Replace(UserVehicles, vehicles);
    }

    private static List<PartStatus> CreateDefaultParts(Vehicle vehicle, VehicleCatalogEntry? entry)
    {
        var vid = vehicle.Id;
        var km = vehicle.KilometrajeActual;
        var today = DateTime.Today;
        return new List<PartStatus>
        {
            new() { VehicleId = vid, Nombre = "Bujías", Categoria = "Pieza", KmVidaUtilIdeal = entry?.VidaUtilBujiasKm ?? 30000, PorcentajeVidaUtil = 100, KmRestantes = entry?.VidaUtilBujiasKm ?? 30000, UltimoCambio = today, KmUltimoCambio = km },
            new() { VehicleId = vid, Nombre = "Aceite de motor", Categoria = "Fluido", KmVidaUtilIdeal = entry?.VidaUtilAceiteKm ?? 10000, PorcentajeVidaUtil = 100, KmRestantes = entry?.VidaUtilAceiteKm ?? 10000, UltimoCambio = today, KmUltimoCambio = km },
            new() { VehicleId = vid, Nombre = "Anticongelante", Categoria = "Fluido", KmVidaUtilIdeal = entry?.VidaUtilAnticongelanteKm ?? 40000, PorcentajeVidaUtil = 100, KmRestantes = entry?.VidaUtilAnticongelanteKm ?? 40000, UltimoCambio = today, KmUltimoCambio = km },
            new() { VehicleId = vid, Nombre = "Filtro de aire", Categoria = "Pieza", KmVidaUtilIdeal = entry?.VidaUtilFiltrosKm ?? 15000, PorcentajeVidaUtil = 100, KmRestantes = entry?.VidaUtilFiltrosKm ?? 15000, UltimoCambio = today, KmUltimoCambio = km },
            new() { VehicleId = vid, Nombre = "Balatas", Categoria = "Pieza", KmVidaUtilIdeal = entry?.VidaUtilFrenosKm ?? 35000, PorcentajeVidaUtil = 100, KmRestantes = entry?.VidaUtilFrenosKm ?? 35000, UltimoCambio = today, KmUltimoCambio = km }
        };
    }

    public void RecalculatePartLife() => _ = RecalculatePartLifeAsync(notify: true);

    public async Task RecalculatePartLifeAsync(bool notify = true)
    {
        if (Vehicle.Id <= 0) return;

        foreach (var part in Parts)
        {
            part.VehicleId = Vehicle.Id;
            var used = Math.Max(0, Vehicle.KilometrajeActual - part.KmUltimoCambio);
            part.KmRestantes = Math.Max(0, part.KmVidaUtilIdeal - used);
            part.PorcentajeVidaUtil = part.KmVidaUtilIdeal <= 0
                ? 0
                : Math.Clamp(part.KmRestantes / part.KmVidaUtilIdeal * 100, 0, 100);

            if (part.KmRestantes <= 500 || part.PorcentajeVidaUtil <= 10)
            {
                var title = $"{part.Nombre} por agotarse";
                var desc = $"Quedan {part.KmRestantes:N0} km de vida útil ({part.PorcentajeVidaUtil:0}%). Cambio recomendado urgente.";
                if (!Alerts.Any(a => !a.Leida && a.Titulo == title))
                {
                    Alerts.Insert(0, new AlertItem
                    {
                        VehicleId = Vehicle.Id,
                        Titulo = title,
                        Descripcion = desc,
                        Nivel = "Alerta",
                        Fecha = DateTime.Now
                    });
                }
                if (notify)
                    await _notifications.NotifyAsync(title, desc, $"part-urgent-{Vehicle.Id}-{part.Nombre}");
            }
            else if (part.PorcentajeVidaUtil <= 25 || part.KmRestantes <= 1500)
            {
                var title = $"{part.Nombre} requiere atención pronto";
                var desc = $"Desgaste recomendado alcanzado ({part.PorcentajeVidaUtil:0}% restante, {part.KmRestantes:N0} km). Programa su cambio.";
                if (!Alerts.Any(a => !a.Leida && a.Titulo == title))
                {
                    Alerts.Insert(0, new AlertItem
                    {
                        VehicleId = Vehicle.Id,
                        Titulo = title,
                        Descripcion = desc,
                        Nivel = "Advertencia",
                        Fecha = DateTime.Now
                    });
                }
                if (notify)
                    await _notifications.NotifyAsync(title, desc, $"part-warn-{Vehicle.Id}-{part.Nombre}");
            }
        }
    }

    public void ReplaceDemoWithRealData()
    {
        IsDemoData = false;
    }

    public async Task LoadAsync() => await InitializeAsync();

    public async Task SaveAsync()
    {
        if (!_initialized) await InitializeAsync();
        if (Vehicle.Id <= 0) return;

        await _gate.WaitAsync();
        try { await SaveCoreAsync(); }
        finally { _gate.Release(); }
    }

    private Task SaveCoreAsync()
    {
        var vid = Vehicle.Id;
        foreach (var p in Parts) p.VehicleId = vid;
        foreach (var r in Records) r.VehicleId = vid;
        foreach (var f in FuelLoads) f.VehicleId = vid;
        foreach (var a in Alerts) a.VehicleId = vid;
        foreach (var t in Trips) t.VehicleId = vid;

        return _database.RunInTransactionAsync(connection =>
        {
            if (CurrentUser is not null)
                connection.Update(CurrentUser);

            connection.Update(Vehicle);
            connection.Execute("DELETE FROM PartStatus WHERE VehicleId = ?", vid);
            connection.Execute("DELETE FROM MaintenanceRecord WHERE VehicleId = ?", vid);
            connection.Execute("DELETE FROM FuelLoad WHERE VehicleId = ?", vid);
            connection.Execute("DELETE FROM AlertItem WHERE VehicleId = ?", vid);
            connection.Execute("DELETE FROM TripRecord WHERE VehicleId = ?", vid);

            connection.InsertAll(Parts);
            connection.InsertAll(Records);
            connection.InsertAll(FuelLoads);
            connection.InsertAll(Alerts);
            connection.InsertAll(Trips);
            connection.InsertOrReplace(new StoreMetadata
            {
                Id = 1,
                IsDemoData = IsDemoData,
                SchemaVersion = CurrentSchemaVersion
            });
        });
    }

    public string ExportJson() => JsonSerializer.Serialize(ToData(), JsonOptions);

    public void ImportJson(string json)
    {
        var data = JsonSerializer.Deserialize<StoreData>(json, JsonOptions)
            ?? throw new InvalidDataException("El respaldo no contiene datos válidos.");
        if (data.Vehicle is null) throw new InvalidDataException("El respaldo no contiene un vehículo.");
        Apply(data);
        IsDemoData = false;
    }

    private StoreData ToData() => new()
    {
        Vehicle = Vehicle,
        Parts = Parts.ToList(),
        Records = Records.ToList(),
        FuelLoads = FuelLoads.ToList(),
        Alerts = Alerts.ToList(),
        Trips = Trips.ToList(),
        IsDemoData = IsDemoData
    };

    private void Apply(StoreData data)
    {
        var incoming = data.Vehicle ?? throw new InvalidDataException("Los datos no contienen vehículo.");
        var currentId = Vehicle.Id;
        var currentUserId = CurrentUser?.Id ?? incoming.UsuarioId;

        Vehicle.CatalogoId = incoming.CatalogoId;
        Vehicle.Marca = incoming.Marca;
        Vehicle.Modelo = incoming.Modelo;
        Vehicle.Año = incoming.Año;
        Vehicle.Vin = incoming.Vin;
        Vehicle.KilometrajeActual = incoming.KilometrajeActual;
        Vehicle.ConsumoIdealKmL = incoming.ConsumoIdealKmL;
        Vehicle.CapacidadTanqueLitros = incoming.CapacidadTanqueLitros;
        Vehicle.FrecuenciaCalibracion = incoming.FrecuenciaCalibracion;
        Vehicle.ProximaCalibracion = incoming.ProximaCalibracion;
        Vehicle.UsuarioId = currentUserId;
        if (currentId > 0) Vehicle.Id = currentId;

        Replace(Parts, data.Parts);
        foreach (var p in Parts) { p.Id = 0; p.VehicleId = Vehicle.Id; }
        Replace(Records, data.Records);
        foreach (var r in Records) r.VehicleId = Vehicle.Id;
        Replace(FuelLoads, data.FuelLoads);
        foreach (var f in FuelLoads) f.VehicleId = Vehicle.Id;
        Replace(Alerts, data.Alerts);
        foreach (var a in Alerts) a.VehicleId = Vehicle.Id;
        Replace(Trips, data.Trips);
        foreach (var t in Trips) t.VehicleId = Vehicle.Id;

        IsDemoData = data.IsDemoData;
    }

    private static void Replace<T>(ObservableCollection<T> target, List<T>? source)
    {
        if (source is null) return;
        target.Clear();
        foreach (var item in source) target.Add(item);
    }

    private sealed class TableNameRow
    {
        public string Name { get; set; } = string.Empty;
    }

    public sealed class StoreData
    {
        public Vehicle? Vehicle { get; set; }
        public List<PartStatus>? Parts { get; set; }
        public List<MaintenanceRecord>? Records { get; set; }
        public List<FuelLoad>? FuelLoads { get; set; }
        public List<AlertItem>? Alerts { get; set; }
        public List<TripRecord>? Trips { get; set; }
        public bool IsDemoData { get; set; }
    }

    [Table("StoreMetadata")]
    public class StoreMetadata
    {
        [PrimaryKey] public int Id { get; set; }
        public bool IsDemoData { get; set; }
        public int SchemaVersion { get; set; }
    }
}
