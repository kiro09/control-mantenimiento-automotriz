namespace ControlMantenimientoAutomotriz.Services;

/// <summary>
/// Servicio de notificaciones locales (Android nativo + notificación en app).
/// Se activa cuando una pieza requiere atención por desgaste recomendado o
/// cuando se detecta un consumo anormal.
/// </summary>
public class NotificationService
{
    private const string NotificationsEnabledKey = "NotificationsEnabled";
#if ANDROID
    private int _nextNotificationId = 1001;
#endif
    private readonly HashSet<string> _sentThisSession = new(StringComparer.OrdinalIgnoreCase);

    public bool IsEnabled
    {
        get => Preferences.Get(NotificationsEnabledKey, true);
        set => Preferences.Set(NotificationsEnabledKey, value);
    }

    public event EventHandler<(string Title, string Message)>? InAppNotificationRaised;

    public async Task NotifyAsync(string title, string message, string? dedupeKey = null)
    {
        if (!IsEnabled)
            return;

        var key = dedupeKey ?? $"{title}|{message}";
        if (!_sentThisSession.Add(key))
            return;

        InAppNotificationRaised?.Invoke(this, (title, message));

#if ANDROID
        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
                if (status != PermissionStatus.Granted)
                    status = await Permissions.RequestAsync<Permissions.PostNotifications>();
                if (status != PermissionStatus.Granted)
                    return;
            }

            var context = Android.App.Application.Context;
            var manager = context.GetSystemService(Android.Content.Context.NotificationService) as Android.App.NotificationManager;
            if (manager is null)
                return;

            const string channelId = "mantenimiento_alertas";
            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                var channel = new Android.App.NotificationChannel(
                    channelId,
                    "Alertas de mantenimiento",
                    Android.App.NotificationImportance.Default)
                {
                    Description = "Avisos de desgaste de piezas y consumo anormal"
                };
                manager.CreateNotificationChannel(channel);
            }

            var builder = new AndroidX.Core.App.NotificationCompat.Builder(context, channelId)
                .SetContentTitle(title)
                .SetContentText(message)
                .SetStyle(new AndroidX.Core.App.NotificationCompat.BigTextStyle().BigText(message))
                .SetSmallIcon(Android.Resource.Drawable.IcDialogAlert)
                .SetAutoCancel(true)
                .SetPriority(AndroidX.Core.App.NotificationCompat.PriorityDefault);

            manager.Notify(_nextNotificationId++, builder.Build());
        }
        catch
        {
            // Evitar fallo si el dispositivo bloquea notificaciones.
        }
#else
        await Task.CompletedTask;
#endif
    }

    public void ResetSessionDedupe() => _sentThisSession.Clear();
}
