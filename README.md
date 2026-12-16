# Control de mantenimiento automotriz

App móvil (.NET MAUI, .NET 10) para llevar el control de mantenimiento de un auto:
bitácora de cambios y mantenimientos, seguimiento de recorridos por GPS,
vida útil de piezas y fluidos por kilometraje, registro de consumo de
gasolina con alertas de consumo anormal, copias de seguridad configurables,
calibración de kilometraje y cambio de propietario por VIN/correo con
código de confirmación.

Las 14 pantallas están basadas en el archivo de Figma
**"Control de mantenimiento automotriz"** (Bienvenida, Iniciar sesión,
Alta de vehículo, Inicio, Detalle de pieza, Bitácora, Registrar
mantenimiento, Registrar gasolina, Consumo, Recorridos/GPS, Alertas,
Ajustes, Cambio de propietario y Perfil).

> Primera ejecución: se muestran datos de demostración (Nissan Versa 2022,
> 48,250 km). La
> pantalla Inicio los identifica hasta que se registre un vehículo real.
> El acceso, la transferencia de propietario, el correo, la sincronización
> y las notificaciones externas aún no tienen backend.

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Workload MAUI: `dotnet workload install maui` (Android: `maui-android`)
- Para compilar y depurar con interfaz: Visual Studio con soporte para .NET 10
  (Windows) o VS Code con la extensión C# Dev Kit.
- Para iOS: una Mac con Xcode (la compilación de iOS no funciona en
  Windows/Linux).

## Compilar y ejecutar

```bash
# Restaurar y compilar solo Android (funciona en Linux/Windows/Mac)
dotnet restore ControlMantenimientoAutomotriz.csproj
dotnet build ControlMantenimientoAutomotriz.csproj -f net10.0-android

# Ejecutar en un emulador o dispositivo Android conectado
dotnet build ControlMantenimientoAutomotriz.csproj -t:Run -f net10.0-android

```

El proyecto usa `net10.0-android` como target principal. En Windows también
agrega `net10.0-windows10.0.19041.0`; puedes compilar ese target con:

```bash
dotnet build ControlMantenimientoAutomotriz.csproj -f net10.0-windows10.0.19041.0
```

## Estructura

```
ControlMantenimientoAutomotriz.csproj
App.xaml / App.xaml.cs            Arranque de la app
AppShell.xaml / .cs               Shell + TabBar (Inicio, Bitácora, Recorridos, Alertas, Perfil)
MauiProgram.cs                    Registro de servicios y páginas (DI)
Models/Models.cs                  Vehicle, MaintenanceRecord, FuelLoad, PartStatus, AlertItem, TripRecord
Services/
  DataStore.cs                    Tablas SQLite (mantenimiento.db3), datos semilla y migración desde datos.json
  ConsumptionService.cs           km/L y detección de consumo anormal + causas por fluido
  GpsTrackingService.cs           Seguimiento GPS (Geolocation) con pausa/reanudación
  BackupService.cs                Exportación/restauración JSON local, frecuencia en Preferences
Views/                            14 pantallas XAML + code-behind (Welcome, Login, VehicleSetup,
                                  Home, PartDetail, Logbook, RegisterMaintenance, RegisterFuel,
                                  Consumption, Trips, Alerts, Settings, OwnerTransfer, Profile)
Platforms/Android/AndroidManifest.xml   Permisos: ubicación, actividad física, notificaciones
Resources/Styles/Colors.xaml     Paleta de Figma (#0F2A43, #FF6B35, #1B9E6B, #F5A623, #E5484D...)
```

## Qué está implementado

- Las 14 pantallas con navegación Shell según los flujos de Figma.
- Persistencia local SQLite con carga de datos antes de abrir las pantallas y
  migración automática desde el anterior `datos.json`. Vehículos, piezas,
  bitácora, cargas, alertas y recorridos usan tablas separadas.
- Registro de mantenimientos y cargas de gasolina; el consumo solo se calcula
  entre cargas consecutivas de tanque lleno y la vida útil se actualiza por km.
- Alertas de vida útil por agotarse y de consumo anormal (gasolina,
  aceite, anticongelante) con posibles causas.
- Seguimiento GPS en primer plano con pausa, finalización y guardado del
  recorrido en SQLite; no detecta automáticamente si el usuario va en auto.
- Copias locales JSON con restauración; la frecuencia se revisa al abrir la app.
- Calibración de kilometraje desde Ajustes.
- Interfaz de cambio de propietario en modo demostración; no envía correo ni
  transfiere datos.

## Qué falta (pendiente)

- **Backend en la nube**: cuentas, sincronización, notificaciones push y
  transferencias reales requieren un servidor y no están implementados.
- **Login real** con correo e identificación personal contra la API.
- **Notificaciones del sistema** (las alertas actuales solo aparecen dentro de la app).
- **Mapa real** en Recorridos (hoy es un placeholder; p. ej. Mapsui o el
  mapa nativo).
- **Envío real del código** de cambio de propietario por correo.
- Icono y splash definitivos de la app.
