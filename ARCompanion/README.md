# Ecos de la Cripta · Ritual AR

Complemento Android del altar de la Égida de las Almas. Este es un proyecto de Unity independiente que forma parte del mismo repositorio y de la misma aventura mediante códigos offline.

## Preparar y compilar

Desde la raíz de EcosDeLaCripta, ejecuta:

```powershell
./Tools/PrepareRitualAR.ps1
./Tools/BuildRitualAR.ps1
```

El primer script toma Vuforia 11.4.4 y la configuración local con licencia del proyecto de laboratorio `../realidadAumentada/Solar`. Para usar otro origen:

```powershell
./Tools/PrepareRitualAR.ps1 -LabProject 'C:/ruta/al/proyecto/Solar'
```

También copia desde el proyecto PC los scripts compartidos de protocolo, secuencia, interfaz y modelo, con sus `.meta`, y el Image Target original. Ejecuta esta preparación después de modificar esos scripts compartidos. Las copias, el SDK y la configuración con licencia son locales y están excluidos de Git.

La clave se lee mediante `VuforiaConfiguration.Vuforia.LicenseKey`, nunca extrayendo campos del YAML: Vuforia puede guardar valores codificados y escapados. La compilación comprueba que la clave se conserve al guardar. Para verificarla además en un proceso nuevo, ejecuta `./Tools/BuildRitualAR.ps1 -AuditLicense`; el resultado queda en `AuditoriaLicencia.txt`, sin mostrar la clave.

La preparación conserva una copia privada en `Local/`, excluida de Git. El script de compilación restaura desde ella la configuración importada antes de cada build, ya que el posprocesado de Vuforia puede modificarla si una exportación falla.

El segundo script utiliza Unity 6000.6.0f1 con Android Build Support, SDK, NDK y OpenJDK. Crea una unión temporal al repositorio desde una ruta ASCII para evitar que Android rechace la ñ de `quinto año`; no mueve el proyecto. La compilación se ejecuta en segundo plano. Revisa `Entregables/RitualAR/BuildAndroid.log` y `ValidacionAndroid.txt` hasta que aparezca `APK: Succeeded`. No abras simultáneamente este proyecto en otra instancia del editor durante la compilación.

Resultados en `Entregables/RitualAR/`:

- `EcosDeLaCripta_RitualAR.apk`: aplicación Android 10+, ARM64, IL2CPP, OpenGL ES 3.
- `InicioAR.png`: revisión visual de la pantalla inicial; no es una captura de seguimiento físico.
- `ValidacionAndroid.txt`: comprobaciones de configuración y lógica, y resultado de compilación.

Para editar, abre `ARCompanion` con Unity 6000.6.0f1. Usa **Ecos Ritual AR > Preparar escena** y **Crear APK Android**. Si compilas desde una ruta con caracteres no ASCII, utiliza el script de compilación. La escena está en `Assets/Scenes/RitualAR.unity`.

## Demostración en Moto G31

1. Instala el APK y concede el permiso de cámara cuando Android lo solicite.
2. En PC, llega al altar posterior al Guardián de Trayectoria y pulsa E. Para ensayar desde el editor, usa **Ecos de la Cripta > Demostrar altar AR (Play Mode)**.
3. Introduce en el celular los seis dígitos que muestra PC y pulsa **Despertar el escudo**.
4. Enfoca la ilustración completa del sello en el monitor. Evita reflejos y ajusta distancia/tamaño hasta ver **Sello reconocido** y el escudo sobre la imagen.
5. Observa los botones que se iluminan y repite su orden. Un fallo vuelve a mostrar la secuencia; perder el seguimiento pausa el ritual y conserva los aciertos.
6. Introduce en PC los ocho dígitos del resultado. El guion solo separa grupos; el campo de PC utiliza los ocho números.
7. Continúa hasta el jefe con las tres cargas de la Égida. Al morir, reintenta desde el punto posterior al ritual.

La compilación y las pruebas lógicas no sustituyen la comprobación física de la cámara: reconocimiento en monitor, estabilidad, escala y permisos deben verificarse en el teléfono.

## Arquitectura

`RitualARController` conecta el seguimiento de Vuforia con `RitualPuzzle`. Las acciones están bloqueadas sin seguimiento y durante la presentación de la secuencia. La recompensa se calcula solo al completar las tres runas. `RitualProtocol` usa una versión y SHA-256 para producir una respuesta determinista compatible entre PC y Android; es un enlace offline para una demostración, no un sistema antifraude. No hay conexión automática entre dispositivos.

La interfaz se crea en ejecución. `RitualARBuild` conserva explícitamente `UI/Default`, `UI/DefaultETC1` y `Sprites/Default` en GraphicsSettings y mediante materiales en Resources. Esto evita que Unity elimine el shader de los paneles y textos al compilar Android. La vista previa se renderiza después de exportar el APK para no mantener recursos gráficos internos ocupados durante su serialización.
