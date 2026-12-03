# U-iPC 2.1.0 Master

Fecha de verificación: 30 de noviembre de 2026. Portafolio académico entregado por separado.

## Cambios

- OrbitCameraRig controla la cámara orbital.
- WorkshopAudio genera SFX y música ambiental original y administra volúmenes.
- ICareerRepository y PlayerPrefsCareerRepository separan el almacenamiento.
- IRepairCommand y PartRepairCommand unifican la entrada de reparación.
- PartPlacementController y MountZone permiten arrastrar una pieza reinstalable a una zona física. Rigidbody cinemático y OnTriggerEnter/Stay detectan el contacto. M inicia o cancela; también hay botón de montaje.
- El HUD está separado en un archivo parcial. Las reglas permanecen en SimulationSession, CareerProfile y PartState.
- La certificación final presenta la victoria de carrera. Se incorpora icono propio.

## Evidencia

Compilación Windows sin errores de build. Suites del modelo: 67 y 309 comprobaciones aprobadas (376 en total). El ejecutable completó doce contratos y dos verificaciones de montaje, con 14 PASS, 0 FAIL y salida 0. El registro de jugador no presentó excepciones en ese recorrido.

El montaje válido asienta la pieza a través del comando; soltar fuera de la zona no instala ni consume stock. Las preferencias de audio dejaron de escribirse durante el inicio para tolerar perfiles con permisos restringidos. El rechazo de guardado se comunica y la sesión puede continuar en memoria.

## Muestra de rendimiento

La siguiente medición es corta, automatizada e incluye capturas; no certifica mínimos de hardware ni rendimiento en otros equipos. El pico es memoria asignada por Unity, no memoria total del proceso.

```
U-iPC Master: recorrido automático, después de 3 s de calentamiento
Frames=2075
DurationSeconds=15.08
AverageFPS=137.57
WorstFrameMs=576.41
UnityAllocatedPeakMiB=107.09
Resolution=1440x900
GPU=NVIDIA GeForce RTX 3050 Laptop GPU
Unity=6000.0.37f1
Scope=Short automated campaign; not a hardware minimum or long-session benchmark.
```

## Límites

Windows x64 es el destino compilado y verificado. No hay builds Android, macOS o WebGL en esta entrega. La beta con participantes externos y los mínimos de hardware siguen pendientes; no se publican resultados inventados. El sistema simula reglas de mantenimiento y no realiza diagnóstico eléctrico real.

[Instalación](INSTALACION_MASTER.md) · [Galería](CAPTURAS_MASTER.md) · [Manual de reglas](MANUAL_V2.md)
