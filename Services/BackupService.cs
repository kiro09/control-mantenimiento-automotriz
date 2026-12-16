namespace ControlMantenimientoAutomotriz.Services;

/// <summary>
/// Copias de seguridad locales en JSON. La frecuencia se guarda en
/// Preferences ("BackupFrequency": "24h" | "7d" | "mes").
/// TODO: subir la copia a la nube (cuenta del usuario) para restaurarla
/// al cambiar de celular, como pide la especificación.
/// </summary>
public class BackupService
{
    private const string FrequencyKey = "BackupFrequency";
    private const string LastBackupKey = "LastBackupUtc";

    private readonly DataStore _store;

    public BackupService(DataStore store)
    {
        _store = store;
    }

    public string Frequency
    {
        get => Preferences.Get(FrequencyKey, "24h");
        set => Preferences.Set(FrequencyKey, value);
    }

    public DateTime? LastBackupUtc
    {
        get
        {
            var value = Preferences.Get(LastBackupKey, string.Empty);
            return DateTime.TryParse(value, out var dt) ? dt : null;
        }
    }

    public bool ShouldBackupNow()
    {
        var last = LastBackupUtc;
        if (last is null)
            return true;

        var interval = Frequency switch
        {
            "7d" => TimeSpan.FromDays(7),
            "mes" => TimeSpan.FromDays(30),
            _ => TimeSpan.FromHours(24)
        };
        return DateTime.UtcNow - last.Value >= interval;
    }

    public async Task<string> ExportAsync()
    {
        var json = _store.ExportJson();
        var fileName = $"respaldo-{DateTime.Now:yyyyMMdd-HHmm}.json";
        var path = Path.Combine(FileSystem.AppDataDirectory, fileName);
        await File.WriteAllTextAsync(path, json);
        Preferences.Set(LastBackupKey, DateTime.UtcNow.ToString("o"));
        return path;
    }

    public async Task<bool> RestoreAsync(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return false;

            var json = await File.ReadAllTextAsync(filePath);
            _store.ImportJson(json);
            await _store.SaveAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public IReadOnlyList<string> ListLocalBackups()
    {
        return Directory.GetFiles(FileSystem.AppDataDirectory, "respaldo-*.json")
            .OrderDescending()
            .ToList();
    }
}
