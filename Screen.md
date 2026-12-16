# Reporte de pantallas — Control de mantenimiento automotriz

## Propósito y alcance

Este documento describe las pantallas que existen en `Views`, su flujo, la tecnología que las implementa y los límites funcionales que conviene explicar en una presentación. Se revisaron las 16 parejas de archivos `.xaml` y `.xaml.cs`, junto con la navegación de Shell, modelos y servicios relacionados.

La aplicación registra información de vehículos, mantenimiento, combustible, alertas y recorridos. La versión revisada guarda los datos localmente en el dispositivo: usa cuentas locales, pero no requiere conexión con un servidor ni una cuenta en la nube para las funciones descritas abajo.

> **Conteo:** actualmente hay 16 pantallas en `Views`. El `README.md` todavía enumera 14; la cifra de este reporte corresponde al código presente.

## Tecnología y estructura

- **Interfaz:** .NET MAUI con XAML para estructura y controles nativos, y C# en code-behind para manejar eventos y actualizar datos. Las páginas heredan de `ContentPage`.
- **Navegación:** .NET MAUI Shell. La barra inferior tiene cinco destinos: Inicio, Bitácora, Recorridos, Alertas y Perfil. Las pantallas de registro, configuración y autenticación se abren como rutas secundarias.
- **Patrón de interfaz:** las páginas acceden a servicios mediante inyección de dependencias, pero la lógica visual está principalmente en los code-behind; no se observa una capa de ViewModels/MVVM.
- **Controles comunes:** `ScrollView`, `Grid`, `Border`, `Entry`, `Picker`, `Button` y `CollectionView`. Los eventos `Clicked`, `Tapped` y `SelectionChanged` conectan los controles con el código C#.
- **Persistencia:** SQLite local (`sqlite-net-pcl`) a través de `DataStore`; preferencias del dispositivo para sesión y ajustes; JSON local para respaldos.
- **Servicios principales:** `DataStore` (cuentas y datos), `VehicleCatalog` (marcas/modelos/intervalos), `ConsumptionService`, `GpsTrackingService`, `BackupService` y `NotificationService`.
- **Plataformas configuradas:** el proyecto apunta a Android y agrega Windows al compilar en Windows. Aunque hay código multiplataforma de MAUI, la configuración actual del proyecto no declara iOS como target.

## Inventario detallado de pantallas

### 1. Inicio del flujo y cuenta

#### 1. Preparación (`StartupPage`)

- **Qué muestra:** indicador de carga y estado de preparación; ofrece reintentar si ocurre un error.
- **Cómo funciona:** al aparecer, inicializa/restaura el almacén local y busca una sesión activa. Si encuentra una cuenta con vehículo, navega a Inicio; si no, a Bienvenida. Puede crear el respaldo automático si venció el intervalo elegido.
- **Tecnología/datos:** `DataStore.TryRestoreSessionAsync()`, preferencias para el usuario activo y `BackupService`.
- **Punto para explicar:** el “inicio de sesión persistente” es local al dispositivo, no una autenticación con un servidor.

#### 2. Bienvenida (`WelcomePage`)

- **Qué muestra:** presentación breve del producto y accesos para crear cuenta o iniciar sesión.
- **Cómo funciona:** los botones navegan a Registro o Acceso. Al empezar el registro, limpia los datos temporales de un intento anterior.
- **Tecnología:** XAML con `ScrollView`, componentes MAUI y navegación Shell.

#### 3. Iniciar sesión (`LoginPage`)

- **Qué muestra:** campos de correo y contraseña, acceso a crear cuenta y recuperación de contraseña. La interfaz incluye una cuenta de demostración.
- **Cómo funciona:** valida que ambos campos tengan contenido y compara localmente el correo y el hash de contraseña. Si la cuenta no tiene vehículo, abre el alta; de lo contrario, va a Inicio. La recuperación pide correo, identificación personal y nueva contraseña, y actualiza la cuenta guardada en SQLite.
- **Tecnología/datos:** `DataStore.LoginAsync()` y `ResetPasswordAsync()`, SQLite y SHA-256 aplicado a la contraseña.
- **Límite importante:** no hay API de autenticación ni correo de recuperación. La comprobación de identidad se realiza contra los datos locales del mismo dispositivo. El hash es SHA-256 sin salt, por lo que no debe presentarse como un sistema de autenticación listo para producción.

#### 4. Crear cuenta (`RegisterPage`)

- **Qué muestra:** nombre, correo, identificación personal, contraseña y confirmación; es el primer paso del alta.
- **Cómo funciona:** exige los campos, comprueba el correo con una validación básica (`@` y `.`), requiere contraseña de al menos cuatro caracteres, compara confirmación y evita correos ya registrados localmente. Guarda temporalmente los datos y pasa al alta del vehículo.
- **Tecnología/datos:** XAML con entradas protegidas para contraseñas; `DataStore.EmailExistsAsync()` y objeto temporal `PendingRegistrationData`.
- **Límite importante:** no confirma correo ni crea una cuenta remota; las reglas de validación son mínimas y deberían endurecerse antes de uso real.

#### 5. Alta/edición de vehículo (`VehicleSetupPage`)

- **Qué muestra:** selectores encadenados de marca, modelo y año, VIN y kilometraje. El título y el guardado cambian según el modo: crear cuenta, añadir otro vehículo o editar el activo.
- **Cómo funciona:** al elegir marca se habilitan modelos; al elegir modelo se cargan años. Valida VIN alfanumérico de 17 caracteres y kilometraje no negativo. En modo creación, termina el registro de la cuenta y crea datos iniciales de piezas/fluidos; en modo edición actualiza el vehículo; en modo agregar lo asocia al usuario y lo deja activo.
- **Tecnología/datos:** `VehicleCatalog`, `NumberParser`, `DataStore` y rutas Shell con parámetro `mode`.
- **Punto para explicar:** el catálogo es local; el texto sobre promedios se alimenta de sus valores, no de una consulta en línea.

### 2. Operación del vehículo

#### 6. Inicio (`HomePage`)

- **Qué muestra:** saludo, vehículo y kilometraje, estado general, kilómetros recorridos hoy, último consumo calculable y las tres piezas/fluidos con menor vida restante. Incluye acceso para registrar mantenimiento.
- **Cómo funciona:** calcula el estado general como promedio de porcentaje de vida útil de las piezas: 60% o más es “Bueno”, 30–59% “Regular” y menos de 30% “Crítico”. Actualiza el estado del GPS y el consumo usando los datos actuales.
- **Tecnología/datos:** `DataStore`, `GpsTrackingService`, `CollectionView` y selección de pieza para abrir el detalle.
- **Punto para explicar:** el indicador general es un resumen calculado de vida útil registrada, no un diagnóstico mecánico del automóvil.

#### 7. Detalle de pieza o fluido (`PartDetailPage`)

- **Qué muestra:** porcentaje y barra de vida útil, kilómetros restantes, kilometraje/fecha del último cambio, historial y recomendaciones.
- **Cómo funciona:** obtiene la pieza seleccionada desde `DataStore`. Marca cambio urgente con 500 km o menos; muestra aviso de desgaste próximo con 25% o menos o 1,500 km o menos. Permite ir al registro de mantenimiento y consultar recomendaciones según el nombre de la pieza.
- **Tecnología/datos:** `PartStatus`, `MaintenanceRecord`, `ConsumptionService` y navegación Shell.
- **Punto para explicar:** los intervalos son estimaciones derivadas del catálogo o valores predeterminados; no son mediciones directas del estado físico.

#### 8. Bitácora (`LogbookPage`)

- **Qué muestra:** historial ordenado por fecha con filtros “Todos”, “Mantenimiento” y “Gasolina”, además de una acción para crear un registro o abrir el resumen de consumo.
- **Cómo funciona:** combina registros de mantenimiento y cargas de gasolina. Al seleccionar un mantenimiento intenta abrir el detalle correspondiente; al seleccionar una carga abre Consumo.
- **Tecnología/datos:** listas en memoria cargadas desde `DataStore`, `CollectionView` y selección de elementos.
- **Punto para explicar:** los datos se guardan por vehículo; la bitácora no requiere conectividad.

#### 9. Registrar mantenimiento (`RegisterMaintenancePage`)

- **Qué muestra:** categoría Pieza/Fluido, elemento, fecha, kilometraje, costo opcional y taller/notas.
- **Cómo funciona:** precarga la pieza si se abrió desde su detalle; valida elemento, kilometraje frente al último kilometraje registrado y costo no negativo. Guarda en la bitácora, reinicia la vida útil del elemento a 100% (excepto el tipo “Gasolina”), recalcula desgaste y alertas, y vuelve a Bitácora.
- **Tecnología/datos:** catálogo local, `NumberParser`, `DataStore.RecalculatePartLifeAsync()` y persistencia SQLite.
- **Punto para explicar:** registrar un servicio actualiza el modelo de desgaste; no comprueba que el taller haya realizado el trabajo.

#### 10. Registrar gasolina (`RegisterFuelPage`)

- **Qué muestra:** nivel del tanque antes/después, litros cargados y rendimiento estimado; presenta el consumo ideal del vehículo.
- **Cómo funciona:** exige litros mayores que cero. Solo calcula km/L cuando la carga anterior y la actual terminan con el tanque lleno; utiliza la diferencia entre kilometrajes y litros de la carga actual. Si el rendimiento queda más de 15% por debajo del ideal, genera alerta y notificación. Luego guarda y abre Consumo.
- **Tecnología/datos:** `FuelLoad`, `ConsumptionService`, `NotificationService` y `DataStore`.
- **Punto para explicar:** el método de tanque lleno evita comparar periodos parciales; si no hay dos cargas consecutivas llenas, muestra que el rendimiento está pendiente.

#### 11. Consumo (`ConsumptionPage`)

- **Qué muestra:** último rendimiento km/L frente al ideal, estado de aceite y anticongelante, recomendaciones y acceso a registrar gasolina.
- **Cómo funciona:** presenta la última carga con rendimiento válido y consulta los estados de aceite/anticongelante en la colección de piezas. Si hay un consumo marcado como anormal, prioriza recomendaciones de ese fluido; de lo contrario, muestra las de gasolina.
- **Tecnología/datos:** `ConsumptionService` y datos del almacén local.
- **Punto para explicar:** las causas son orientación general basada en reglas, no análisis de sensores ni diagnóstico profesional.

#### 12. Recorridos (`TripsPage`)

- **Qué muestra:** mapa, métricas de hoy, semana y mes, estado GPS, indicador de desplazamiento, controles para iniciar/pausar/reanudar/finalizar y lista histórica seleccionable.
- **Cómo funciona:** el servicio toma ubicaciones en primer plano cada cinco segundos. Acumula distancias de 3 m a menos de 1 km cuando la velocidad calculada es al menos 12 km/h; identifica velocidades entre 0.8 y 12 km/h como caminata y no las suma. Al finalizar guarda distancia, duración y puntos de ruta, y suma los kilómetros al vehículo. El usuario puede pausar si cambia de transporte.
- **Tecnología/datos:** `Geolocation` de MAUI, permisos de ubicación, `GpsTrackingService`, `TripRecord` y un `WebView` que dibuja el mapa con Leaflet, teselas de OpenStreetMap y recursos cargados desde CDN.
- **Límites importantes:** se necesita permiso y servicio de ubicación activo. El seguimiento está planteado en primer plano, no como rastreo autónomo en segundo plano. La carga del mapa/teselas depende de Internet; el kilometraje se filtra mediante velocidad, no por una identificación segura del medio de transporte.

#### 13. Alertas (`AlertsPage`)

- **Qué muestra:** cantidad de alertas pendientes, lista por estado/fecha con nivel de color y acción para marcar todas como leídas.
- **Cómo funciona:** al aparecer recalcula la vida útil y guarda. Al abrir una alerta la marca como leída y dirige al detalle de la pieza, Consumo o Ajustes según el título. Las alertas de desgaste se generan con umbrales de 500 km/10% y 1,500 km/25%.
- **Tecnología/datos:** `AlertItem`, `DataStore`, `CollectionView` y `NotificationService`.
- **Punto para explicar:** las alertas son generadas por reglas locales. Android puede mostrar notificaciones del sistema si están habilitadas; en otras plataformas la implementación de notificación del sistema no es equivalente.

### 3. Cuenta y preferencias

#### 14. Ajustes (`SettingsPage`)

- **Qué muestra:** frecuencia y acciones de respaldo, calibración del kilometraje y switches de GPS/notificaciones.
- **Cómo funciona:** exporta la información a JSON local, restaura un archivo elegido por el usuario tras confirmación, programa recordatorios de calibración mensual/semestral/anual, actualiza el kilometraje ingresado y recalcula vida útil. Los switches habilitan/pausan seguimiento GPS y habilitan/deshabilitan notificaciones.
- **Tecnología/datos:** `BackupService`, `FilePicker`, `Preferences`, `GpsTrackingService`, `NotificationService` y `DataStore`.
- **Límites importantes:** los respaldos no salen del dispositivo. La frecuencia se evalúa al iniciar la app, no es una sincronización permanente en segundo plano. La restauración reemplaza los datos cargados de la cuenta/vehículo activo.

#### 15. Cambio de propietario (`OwnerTransferPage`)

- **Qué muestra:** VIN de solo lectura, correo del nuevo dueño, código de cuatro dígitos, advertencia y botones para generar/confirmar transferencia.
- **Cómo funciona:** genera un código local que se muestra en una alerta de la propia app. Tras validar el código y confirmar, busca una cuenta local con ese correo y reasigna el vehículo; el historial está vinculado al identificador del vehículo y queda asociado al nuevo dueño. El comprador debe tener una cuenta en ese mismo almacén local.
- **Tecnología/datos:** `Random.Shared`, `DataStore.TransferActiveVehicleAsync()` y SQLite local.
- **Límite importante:** no se envía código por correo ni hay validación de identidad fuera del dispositivo. Es una transferencia local de demostración, no una transferencia segura entre dispositivos o usuarios remotos.

#### 16. Perfil (`ProfilePage`)

- **Qué muestra:** identidad, vehículo activo, VIN/kilometraje, acciones para editar/agregar/cambiar vehículo, ajustes/respaldo, transferencia y cierre de sesión.
- **Cómo funciona:** permite cambiar vehículo cuando hay más de uno, navegar a configuración o transferencia y cerrar sesión después de confirmación. El cierre limpia el contexto activo y devuelve a Bienvenida, pero no borra las cuentas guardadas.
- **Tecnología/datos:** `DataStore`, `DisplayActionSheet` y Shell.
- **Pendiente visible:** “Ayuda y soporte / Apelar suspensión de cuenta” aparece como tarjeta, pero no tiene gesto ni manejador conectado en el XAML/code-behind revisado.

## Flujo principal para presentar

1. **Arranque:** Startup intenta restaurar la sesión local; lleva a Bienvenida o Inicio.
2. **Primera configuración:** Bienvenida → Crear cuenta → datos personales → alta del vehículo.
3. **Uso cotidiano:** Inicio resume el estado; desde la barra inferior se accede a Bitácora, Recorridos, Alertas y Perfil.
4. **Mantenimiento:** Inicio/Bitácora → registrar servicio → reinicio de la vida estimada → recálculo y alertas.
5. **Combustible:** Bitácora/Consumo → registrar carga → cálculo entre cargas llenas → alerta si queda por debajo del umbral.
6. **Recorridos:** activar GPS → pausar/reanudar si corresponde → finalizar y guardar recorrido → sumar distancia al kilometraje del vehículo.
7. **Respaldo y propietario:** Perfil → Ajustes para exportar/restaurar en el dispositivo; Perfil → Cambio de propietario para transferir a otra cuenta local.

## Preguntas frecuentes para la exposición

**¿La aplicación necesita Internet?**  
Las operaciones y persistencia principales son locales. El mapa de Recorridos obtiene Leaflet y teselas de OpenStreetMap desde Internet; sin conectividad puede no mostrarse el mapa completo.

**¿Dónde se almacenan los datos?**  
En SQLite dentro del almacenamiento privado de la aplicación. Los respaldos se exportan como archivos JSON locales.

**¿Hay backend, sincronización o cuentas en la nube?**  
No en esta versión. Registro, acceso, recuperación y transferencia se resuelven en la base local del dispositivo.

**¿El estado del auto es un diagnóstico mecánico?**  
No. Se calcula a partir de intervalos de kilometraje, registros ingresados por el usuario y reglas predeterminadas. Las recomendaciones son informativas.

**¿Cómo se calcula el consumo?**  
Se comparan kilómetros entre dos cargas consecutivas cuyo nivel posterior fue “Lleno”, dividido entre los litros de la carga actual. Se marca anormal si es menor que 85% del ideal del vehículo.

**¿El GPS distingue automáticamente un automóvil?**  
No con certeza. Usa velocidad y distancia GPS para filtrar trayectos lentos; la pantalla recomienda pausar el seguimiento al usar otro transporte.

**¿Qué debe construirse para llevarla a producción?**  
Backend de identidad/sincronización, recuperación de cuenta por canal verificado, transferencia remota con autorización, almacenamiento seguro de credenciales, notificaciones multiplataforma y pruebas de permisos/seguimiento GPS. También conviene implementar la acción de soporte pendiente y fortalecer validaciones.

## Observaciones de alcance

- El `README.md` indica que el mapa es un placeholder, pero el código actual genera un mapa web con Leaflet/OpenStreetMap; su funcionamiento visual depende de recursos externos.
- El `README.md` enumera 14 pantallas; la carpeta contiene 16 páginas implementadas y descritas aquí.
- Se muestra una cuenta de demostración en la pantalla de acceso y hay datos de demostración precargados. Debe distinguirse de un registro real.
- Los respaldos, la sesión, autenticación, transferencia y notificaciones deben describirse como funciones locales; no afirmar sincronización o envío de correo.
- El proyecto no usa ViewModels dedicados: para cambios o mantenimiento, la lógica de pantalla está en `Views/*.xaml.cs` y los datos/reglas en `Services`.

## Referencias del código

- Navegación: [AppShell.xaml](../AppShell.xaml) y [AppShell.xaml.cs](../AppShell.xaml.cs)
- Configuración y DI: [ControlMantenimientoAutomotriz.csproj](../ControlMantenimientoAutomotriz.csproj) y [MauiProgram.cs](../MauiProgram.cs)
- Datos: [Models.cs](../Models/Models.cs) y [DataStore.cs](../Services/DataStore.cs)
- Reglas: [ConsumptionService.cs](../Services/ConsumptionService.cs), [GpsTrackingService.cs](../Services/GpsTrackingService.cs), [BackupService.cs](../Services/BackupService.cs), [NotificationService.cs](../Services/NotificationService.cs)
