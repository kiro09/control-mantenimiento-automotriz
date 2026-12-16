# Guía de Arquitectura y Desarrollo: Control de Mantenimiento Automotriz

Este documento contiene las especificaciones técnicas, de diseño UI/UX, arquitectura de datos y reglas de negocio para construir la aplicación móvil **"Control de Mantenimiento Automotriz"** utilizando **Antigravity**.

---

## 1. Stack Tecnológico y Configuración del Proyecto

* **Framework:** .NET MAUI (Multi-platform App UI)
* **Target Framework:** `net10.0-android`
* **Patrón de Arquitectura:** MVVM (Model-View-ViewModel) utilizando `CommunityToolkit.Mvvm`.
* **Base de Datos Local:** SQLite (`sqlite-net-pcl` y `SQLitePCLRaw.bundle_green`).
* **Servicios Nativos (Android):**
  * `Microsoft.Maui.Devices.Sensors` / `Geolocation` (Seguimiento GPS en primer y segundo plano).
  * `Plugin.LocalNotification` (Alertas locales de mantenimiento y anomalías de fluidos).
  * Reconocimiento de Actividad Física (`ActivityRecognitionClient` de Google Play Services o análisis de velocidad/acelerómetro para descartar caminatas o bicicleta).
* **Almacenamiento en la Nube / Respaldos:** Serialización JSON de la base de datos SQLite hacia almacenamiento en la nube (Firebase / Supabase / API REST simulada) con frecuencia configurable.

### Paquetes NuGet Requeridos
```xml
<ItemGroup>
    <PackageReference Include="sqlite-net-pcl" Version="1.9.172" />
    <PackageReference Include="SQLitePCLRaw.bundle_green" Version="2.1.8" />
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.2.2" />
    <PackageReference Include="CommunityToolkit.Maui" Version="9.0.0" />
    <PackageReference Include="Plugin.LocalNotification" Version="11.1.3" />
</ItemGroup>
```

### Permisos en `Platforms/Android/AndroidManifest.xml`
```xml
<uses-permission android:name="android.permission.ACCESS_FINE_LOCATION" />
<uses-permission android:name="android.permission.ACCESS_COARSE_LOCATION" />
<uses-permission android:name="android.permission.ACCESS_BACKGROUND_LOCATION" />
<uses-permission android:name="android.permission.ACTIVITY_RECOGNITION" />
<uses-permission android:name="android.permission.POST_NOTIFICATIONS" />
<uses-permission android:name="android.permission.FOREGROUND_SERVICE" />
<uses-permission android:name="android.permission.FOREGROUND_SERVICE_LOCATION" />
```

---

## 2. Sistema de Diseño (UI/UX)

Para replicar con exactitud los prototipos visuales, define los siguientes recursos globales en `Resources/Styles/Colors.xaml` y `Styles.xaml`:

### Paleta de Colores
* **Fondo Principal (App Background):** `#F4F5F7` (Gris claro neutro)
* **Fondo Tarjetas (Card Surface):** `#FFFFFF` (Blanco puro con `CornerRadius="16"` y borde sutil `#E5E7EB`)
* **Azul Marino Oscuro (Brand Dark / Splash / Botones secundarios):** `#0F263D`
* **Naranja Primario (Botones de acción principales / Logo):** `#FF6B2B`
* **Texto Principal:** `#111827`
* **Texto Secundario / Subtítulos:** `#6B7280`
* **Estados / Semáforo:**
  * **Óptimo / Verde:** `#16A34A` (Fondo suave: `#DCFCE7`)
  * **Advertencia / Amarillo-Naranja:** `#F59E0B` (Fondo suave: `#FEF3C7`)
  * **Crítico / Rojo:** `#DC2626` (Fondo suave: `#FEE2E2`)

### Estructura de Navegación (`AppShell.xaml`)
* **Flujo de Autenticación (Sin TabBar):**
  1. `01 BienvenidaPage` (Fondo `#0F263D`, logo circular naranja con letra "A", checklist blanco, botones "Crear cuenta" e "Iniciar sesión").
  2. `02 LoginPage` / `RegistroPage` (Campos redondeados `CornerRadius="12"`, enlace de recuperación y banner informativo de respaldo en la nube).
  3. `03 AltaVehiculoPage` (Selectores en cascada para Marca y Modelo, Año, VIN de 17 caracteres y Kilometraje actual).
* **Flujo Principal (`TabBar` inferior con 5 pestañas):**
  1. **Inicio** (`DashboardPage`)
  2. **Bitácora** (`BitacoraPage`)
  3. **Recorridos** (`RecorridosPage`)
  4. **Alertas** (`AlertasPage`)
  5. **Perfil** (`PerfilPage`)

---

## 3. Esquema de Base de Datos SQLite

Crea una clase `DatabaseService.cs` que inicialice las siguientes tablas al arrancar la app:

### Tabla 1: `CatalogoVehiculo` (Valores estándar precargados)
Almacena los parámetros ideales de fábrica para comparar el consumo real contra el ideal.
```csharp
public class CatalogoVehiculo
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Marca { get; set; }
    public string Modelo { get; set; }
    public string Tipo { get; set; } // Sedán, SUV/Camioneta, Hatchback, Pickup
    public int AnioInicio { get; set; }
    public int AnioFin { get; set; }
    public double ConsumoGasolinaIdealKmL { get; set; } // Ej: 15.0 km/L
    public double CapacidadTanqueLitros { get; set; }   // Ej: 41.0 L
    public int VidaUtilAceiteKm { get; set; }           // Ej: 10000 km
    public int VidaUtilBujiasKm { get; set; }           // Ej: 30000 km
    public int VidaUtilAnticongelanteKm { get; set; }   // Ej: 40000 km
    public int VidaUtilFrenosKm { get; set; }           // Ej: 35000 km
    public int VidaUtilFiltrosKm { get; set; }          // Ej: 15000 km
}
```

### Tabla 2: `Usuario`
```csharp
public class Usuario
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string NombreCompleto { get; set; }
    public string Correo { get; set; }
    public string IdentificacionPersonal { get; set; } // CURP o ID único para control antifraude
    public string PasswordHash { get; set; }
    public bool CuentaSuspendida { get; set; }
    public string FrecuenciaRespaldo { get; set; } // "24h", "7d", "30d"
    public DateTime UltimoRespaldo { get; set; }
}
```

### Tabla 3: `VehiculoUsuario`
```csharp
public class VehiculoUsuario
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int CatalogoId { get; set; }
    public string Marca { get; set; }
    public string Modelo { get; set; }
    public int Anio { get; set; }
    public string VIN { get; set; }
    public double KilometrajeActual { get; set; }
    public bool EsVehiculoActivo { get; set; }
    public string FrecuenciaCalibracion { get; set; } // "1m", "6m", "12m"
    public DateTime ProximaCalibracion { get; set; }
}
```

### Tabla 4: `ComponenteVehiculo` (Estado de piezas y fluidos)
Al dar de alta un auto, se insertan por defecto como piezas nuevas ($100\%$) o calculadas según el kilometraje inicial.
```csharp
public class ComponenteVehiculo
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int VehiculoId { get; set; }
    public string Nombre { get; set; } // "Bujías", "Aceite de motor", "Anticongelante", "Balatas", "Filtro de aire"
    public string Tipo { get; set; }   // "Pieza" o "Fluido"
    public double KilometrajeInstalacion { get; set; }
    public int VidaUtilIdealKm { get; set; }
    public DateTime FechaUltimoCambio { get; set; }
    public bool ConsumoAnormalDetectado { get; set; }
}
```

### Tabla 5: `RegistroBitacora` (Mantenimientos y Cargas de Gasolina)
```csharp
public class RegistroBitacora
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int VehiculoId { get; set; }
    public string Categoria { get; set; } // "Mantenimiento" o "Gasolina"
    public string Titulo { get; set; }    // Ej: "Cambio de bujías", "Carga de gasolina • 8 L"
    public DateTime Fecha { get; set; }
    public double KilometrajeAlMomento { get; set; }
    public decimal Costo { get; set; }
    public string NotasTaller { get; set; }
    // Campos específicos para gasolina:
    public double LitrosAntes { get; set; }
    public double LitrosCargados { get; set; }
    public double LitrosDespues { get; set; }
    public double RendimientoCalculadoKmL { get; set; }
}
```

### Tabla 6: `RecorridoGPS` y `Alerta`
```csharp
public class RecorridoGPS
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int VehiculoId { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public double DistanciaKm { get; set; }
    public int DuracionMinutos { get; set; }
}

public class Alerta
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int VehiculoId { get; set; }
    public string Titulo { get; set; }
    public string Descripcion { get; set; }
    public string Severidad { get; set; } // "Advertencia", "Critica", "Info"
    public DateTime FechaCreacion { get; set; }
    public bool Leida { get; set; }
}
```

---

## 4. Seed Data: Catálogo de Autos Comunes en México (2 Modelos por Marca)

Al inicializar SQLite por primera vez (`SeedDatabaseAsync()`), inserta los siguientes **16 modelos (8 marcas líderes en México)** con sus valores técnicos reales aproximados:

| Marca | Modelo | Tipo | Años | Consumo Ideal ($\text{km/L}$) | Tanque ($\text{L}$) | Aceite ($\text{km}$) | Bujías ($\text{km}$) | Anticongelante ($\text{km}$) |
| :--- | :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| **Nissan** | Versa | Sedán | 2020–2026 | $15.0$ | $41$ | $10,000$ | $30,000$ | $40,000$ |
| **Nissan** | Kicks | Camioneta (SUV) | 2020–2026 | $14.2$ | $41$ | $10,000$ | $30,000$ | $40,000$ |
| **Chevrolet** | Aveo | Sedán | 2020–2026 | $14.8$ | $45$ | $10,000$ | $25,000$ | $40,000$ |
| **Chevrolet** | Tracker | Camioneta (SUV) | 2021–2026 | $13.8$ | $44$ | $10,000$ | $30,000$ | $40,000$ |
| **Volkswagen** | Jetta | Sedán | 2020–2026 | $14.5$ | $50$ | $15,000$ | $40,000$ | $50,000$ |
| **Volkswagen** | Taos | Camioneta (SUV) | 2021–2026 | $13.5$ | $50$ | $15,000$ | $40,000$ | $50,000$ |
| **Toyota** | Corolla | Sedán | 2020–2026 | $16.5$ | $50$ | $10,000$ | $45,000$ | $50,000$ |
| **Toyota** | RAV4 | Camioneta (SUV) | 2020–2026 | $13.2$ | $55$ | $10,000$ | $45,000$ | $50,000$ |
| **Kia** | K3 (antes Rio) | Sedán | 2020–2026 | $15.2$ | $45$ | $10,000$ | $30,000$ | $40,000$ |
| **Kia** | Seltos | Camioneta (SUV) | 2020–2026 | $13.6$ | $50$ | $10,000$ | $30,000$ | $40,000$ |
| **Mazda** | Mazda3 | Sedán | 2020–2026 | $14.0$ | $51$ | $10,000$ | $40,000$ | $45,000$ |
| **Mazda** | CX-5 | Camioneta (SUV) | 2020–2026 | $12.5$ | $56$ | $10,000$ | $40,000$ | $45,000$ |
| **Hyundai** | Grand i10 | Sedán | 2020–2026 | $16.8$ | $37$ | $10,000$ | $25,000$ | $40,000$ |
| **Hyundai** | Creta | Camioneta (SUV) | 2021–2026 | $14.0$ | $50$ | $10,000$ | $30,000$ | $40,000$ |
| **Ford** | Mustang | Deportivo | 2020–2026 | $9.5$ | $61$ | $10,000$ | $40,000$ | $45,000$ |
| **Ford** | Ranger | Camioneta (Pickup) | 2020–2026 | $10.8$ | $80$ | $10,000$ | $40,000$ | $50,000$ |

---

## 5. Detalle de Pantallas y Lógica de Negocio (14 Vistas)

Cada pantalla debe construirse siguiendo fielmente la distribución visual de los mockups:

### 01. Bienvenida / Crear Cuenta (`WelcomePage.xaml`)
* **Diseño:** Fondo sólido `#0F263D`. Círculo naranja `#FF6B2B` centrado arriba con la letra `A` en blanco negrita. Título "Control de mantenimiento automotriz". Dos tarjetas blancas redondeadas con viñetas de verificación ($\checkmark$).
* **Acciones:** Botón naranja `Crear cuenta` y botón blanco `Iniciar sesión`.

### 02. Iniciar Sesión (`LoginPage.xaml`)
* **Diseño:** Fondo `#F4F5F7`, flecha de retroceso superior izquierda. Campos blancos con borde sutil para `Correo electrónico` y `Contraseña`. Enlace `¿Olvidaste tu contraseña?`, botón naranja `Entrar` y tarjeta gris inferior indicando respaldo en la nube.

### 03. Alta de Vehículo (`RegisterVehiclePage.xaml`)
* **Diseño:** Título `Da de alta tu auto`. `Picker` estilizado como caja blanca redondeada para **Marca**, fila doble con **Modelo** y **Año**, campo **VIN** (validación de longitud 17) y **Kilometraje actual**.
* **Lógica:** Al presionar `Guardar vehículo`, busca el registro en `CatalogoVehiculo` y crea automáticamente los registros base en `ComponenteVehiculo` (Bujías, Aceite de motor, Anticongelante).

### 04. Inicio / Dashboard (`DashboardPage.xaml`)
* **Encabezado:** Saludo `Hola, [Nombre]`, subtítulo `[Modelo] [Año] • [Kilometraje] km`, y badge verde `Buen estado` (o amarillo/rojo según salud promedio).
* **Tarjeta Principal:** `Estado general del auto` con porcentaje grande (ej. `87% • Bueno`) y barra de progreso verde.
* **Grid de 2 Columnas:**
  * Izquierda: `Recorrido hoy` (`32 km` + punto verde `GPS activo`).
  * Derecha: `Consumo` (`14.2 km/L` + subtítulo `Ideal: 15.0 km/L`).
* **Lista `Próximos mantenimientos`:** Tarjetas blancas con indicador vertical izquierdo de color (Naranja/Verde/Rojo), nombre de la pieza, texto descriptivo (ej. `Vida útil por agotarse en 1,200 km`) y porcentaje a la derecha.
* **Botón Inferior:** Naranja completo `+ Registrar mantenimiento`.

### 05. Detalle de Pieza / Fluido (`ComponentDetailPage.xaml`)
* **Diseño:** Se abre al tocar cualquier tarjeta de `Próximos mantenimientos`. Muestra tarjeta de `Vida útil restante` con barra de progreso, tarjeta de `Último cambio` (kilómetros recorridos desde el cambio, fecha y alerta de aviso a los $500\text{ km}$), sección `Historial` de cambios previos y dos botones inferiores: `Registrar cambio de [pieza]` (Naranja) y `Ver recomendaciones` (Blanco).

### 06. Bitácora (`BitacoraPage.xaml`)
* **Diseño:** Filtros tipo píldora en la parte superior: `Todos` (activo en `#0F263D`), `Mantenimiento`, `Gasolina`. Lista cronológica de eventos con barra lateral de color, fecha, kilometraje y costo o rendimiento ($\text{km/L}$). Botón inferior `+ Nuevo registro` que abre un ActionSheet para elegir entre Registrar Mantenimiento o Registrar Gasolina.

### 07. Registrar Mantenimiento (`AddMaintenancePage.xaml`)
* **Diseño:** Selector segmentado de dos botones grandes: `Pieza` (activo `#0F263D`) y `Fluido`. Campos para seleccionar la pieza/fluido, `Fecha`, `Kilometraje`, `Costo (opcional)` y `Taller / notas`.
* **Lógica:** Al pulsar `Guardar en bitácora`, actualiza `KilometrajeInstalacion` del componente elegido al kilometraje ingresado, reiniciando su vida útil al $100\%$ y limpiando alertas de consumo anormal.

### 08. Registrar Gasolina (`AddFuelPage.xaml`)
* **Diseño:** Campos para `Gasolina antes de cargar` (ej. `1/4 de tanque • 10 L`), `¿Cuánto vas a cargar?` (`8 litros`) y `Gasolina después de cargar` (`1/2 tanque • 18 L`).
* **Cálculo en Tiempo Real:** Tarjeta inferior que muestra el `Consumo estimado de este periodo` ($\text{km/L}$).
  $$\text{Rendimiento} = \frac{\text{Km}_{\text{actual}} - \text{Km}_{\text{carga\_anterior}}}{\text{Litros}_{\text{consumidos}}}$$
  Si el rendimiento es menor al $80\%$ del valor ideal del catálogo, muestra advertencia roja de consumo excesivo y genera una `Alerta`.

### 09. Consumo y Diagnóstico de Fluidos (`ConsumptionPage.xaml`)
* **Diseño:** Tarjeta de `Gasolina • últimos 30 días` con gráfico de barras segmentadas de colores, tarjeta de `Aceite de motor` (`Consumo normal`), tarjeta de `Anticongelante` con triángulo de alerta roja (`Consumo anormal: recargas frecuentes`) y tarjeta de diagnóstico:
  * **Posibles causas del consumo de anticongelante:** Fuga en mangueras o radiador, Tapón del radiador dañado, Junta de culata desgastada.

### 10. Recorridos / GPS (`TripsPage.xaml`)
* **Diseño:** Contenedor oscuro `#0F263D` simulando vista de mapa con `Recorrido de hoy`, kilómetros, tiempo y estado `GPS activo`. Dos tarjetas métricas (`Esta semana` y `Este mes`). Tarjeta de `Detección de desplazamiento` (explica que caminar o ir en bici no suma km). Botón oscuro `Pausar seguimiento` y botón blanco `Ver historial de recorridos`.
* **Lógica GPS y Actividad Física:**
  * El servicio en segundo plano calcula la distancia mediante la fórmula de Haversine entre coordenadas consecutivas.
  * **Filtro Anti-inflado:** Si la velocidad sostenida es menor a $12\text{ km/h}$ (caminata/bicicleta) o el sensor `ActivityRecognition` detecta `WALKING` / `ON_BICYCLE`, el sistema descarta esos metros y no los suma al odómetro del vehículo.

### 11. Alertas (`AlertsPage.xaml`)
* **Diseño:** Contador superior en rojo (`3 alertas activas`). Lista de tarjetas con borde lateral de color según severidad (`Bujías por agotarse`, `Consumo anormal de anticongelante`, `Calibración de kilometraje`). Botón naranja `Marcar todas como leídas`.

### 12. Ajustes (`SettingsPage.xaml`)
* **Diseño:**
  * **Copias de seguridad:** Interruptores (`Switch`) excluyentes para `Cada 24 horas`, `Cada 7 días`, `Cada mes` con marca de tiempo de última copia.
  * **Calibración de kilometraje:** Selector de frecuencia (`Cada mes • Cada 6 meses • Cada año`) y modal para ingresar el kilometraje real del tablero y corregir desfases del GPS.
  * **Seguimiento GPS:** Switch rápido para pausar el rastreo.
  * **Notificaciones:** Configuración de alertas push locales.

### 13. Cambio de Propietario (`TransferOwnershipPage.xaml`)
* **Diseño:** Muestra el `VIN del vehículo` (solo lectura), campo para ingresar `Correo del nuevo dueño`, tarjeta con borde rojo `Alerta de precaución` advirtiendo que la acción es irreversible, 4 cajas individuales para el `Código de confirmación` (OTP de 4 dígitos enviado al dueño actual) y botón naranja `Aceptar y transferir`.
* **Lógica Antifraude:** Transfiere todo el historial y kilometraje exacto al nuevo usuario. Si el nuevo dueño reporta manipulación fraudulenta dentro de los primeros $30\text{ días}$, el sistema marca la `IdentificacionPersonal` del vendedor como suspendida (`CuentaSuspendida = true`).

### 14. Perfil / Cuenta (`ProfilePage.xaml`)
* **Diseño:** Tarjeta superior con avatar circular oscuro con iniciales (`AK`), nombre completo y correo. Sección `Mi vehículo` con botón `Editar`, opciones de menú en tarjetas blancas: `Agregar otro vehículo (+)`, `Copia de seguridad (Restaurar en este dispositivo)`, `Cambio de propietario`, `Ayuda y soporte (Apelar suspensión de cuenta)` y botón oscuro final `Cerrar sesión`.

---

## 6. Prompt Sugerido para Ejecutar en Antigravity

Si deseas darle una instrucción directa al agente de **Antigravity** para que genere la solución paso a paso, copia y pega lo siguiente:

> *"Actúa como un arquitecto senior de .NET MAUI. Crea una solución llamada `ControlMantenimientoAuto` orientada a `net10.0-android` usando MVVM (`CommunityToolkit.Mvvm`) y `sqlite-net-pcl`. Implementa todas las tablas, la precarga de los 16 modelos de autos mexicanos y las 14 vistas descritas en el archivo `PLAN_DESARROLLO_ANTIGRAVITY.md`. Respeta estrictamente la paleta de colores (`#0F263D`, `#FF6B2B`, `#F4F5F7`, `#FFFFFF`), bordes redondeados de 16px, y la lógica de cálculo de vida útil de componentes, rendimiento de combustible ($\text{km/L}$), filtro de velocidad GPS ($\ge 12\text{ km/h}$) para evitar inflar kilometraje, calibración de odómetro y transferencia de propiedad con código OTP."*