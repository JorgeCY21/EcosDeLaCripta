# Ecos de la Cripta

Proyecto de videojuego 3D desarrollado en Unity. Incluye menú, instrucciones y un nivel de seis criptas con enemigos, trampas, mejoras, un guardián de ataque predictivo y un jefe final.

## Abrir el proyecto

1. Instala **Unity 6000.3.15f1** desde Unity Hub.
2. Añade esta carpeta como proyecto en Unity Hub.
3. Abre `Assets/Scenes/MainMenu.unity` y pulsa **Play**.

Para generar una versión de Windows de 64 bits, usa **Ecos de la Cripta > Crear ejecutable Windows** en el menú del Editor. El resultado se guarda en `Entregables/EcosDeLaCripta_Windows/`, una carpeta local excluida de Git.

## Controles

| Acción | Control |
| --- | --- |
| Moverse | WASD |
| Apuntar y disparar | Ratón y clic izquierdo |
| Saltar | Espacio |
| Impulso | Shift |
| Alternar vista cenital / primera persona | T |

El proyecto conserva los archivos `.meta` de Unity para mantener las referencias entre escenas, scripts y recursos. Las carpetas generadas como `Library` se crean automáticamente al abrirlo.

## Enjambre de almas: flocking (Laboratorio 08)

La tercera sala es una arena de 15 × 15 baldosas, con diez almas junto al altar verde y obstáculos distribuidos hacia los bordes para dejar espacio al combate. Sus pasillos de entrada y salida tienen tres baldosas de largo. Patrullan en grupo, persiguen al jugador dentro de la sala y regresan al altar cuando sale. Cada alma tiene 2 puntos de vida y entrega 45 puntos al morir. El enjambre comparte un intervalo de ataque de 1.15 segundos y hace 1 punto de daño por contacto. El impulso evasivo conserva su invulnerabilidad habitual.

`SoulFlock` combina reglas locales de Boids en el plano XZ; `SoulAgent` aplica el movimiento mediante `CharacterController` y utiliza el sistema de vida y proyectiles existente. Se toman instantáneas de posiciones y velocidades antes de calcular las fuerzas para que todos los agentes observen el mismo estado del grupo.

| Regla | Aplicación | Peso inicial |
| --- | --- | --- |
| Separación | Alejarse de vecinos a menos de 1.05 unidades; los más próximos influyen más. | 2.1 |
| Alineación | Aproximar la velocidad media de los vecinos. | 0.85 |
| Cohesión | Acercarse al centro de los vecinos visibles. | 0.65 |
| Objetivo | Patrullar alrededor del altar, perseguir o regresar. | 1.0 |
| Obstáculos | Buscar una dirección libre frente a paredes y objetos sólidos. | 3.2 |

El radio de vecindad inicial es 3.2 unidades. La separación predomina sobre la cohesión para dejar espacio al combate. La fuerza y la velocidad están limitadas; hay anticipación de límites y una restricción final que impide abandonar la sala. Los muertos dejan de influir inmediatamente. Ningún alma dirige a las demás. La búsqueda de vecinos es O(n²), apropiada para este encuentro de diez agentes; no se crean listas por frame.

Para experimentar, selecciona `Level1/EnjambreDeAlmas` en la jerarquía y ajusta pesos, radios y velocidades en el Inspector. Con Gizmos activos, la selección muestra los límites en cian, la vecindad de un alma en amarillo, la separación en rojo y las velocidades en cian durante Play Mode. Aumentar cohesión compacta el grupo; aumentar separación lo dispersa; aumentar alineación sincroniza el movimiento.

El nivel tiene 22 enemigos en total: 12 clásicos y 10 almas. Los cinco sellos requieren 2, 5, 15, 18 y 19 bajas acumuladas. La victoria sigue dependiendo del jefe final.

Ejecuta **Ecos de la Cripta > Validar enjambre de almas** fuera de Play Mode y con la escena guardada para verificar conteos, patrulla, persecución, reagrupamiento, proyectiles, puntaje y apertura del sello. El resultado queda en `Temp/SoulFlockValidation.txt`; las capturas de patrulla y persecución, en `Temp/SoulFlock.png` y `Temp/SoulFlockChase.png`. La prueba vuelve a abrir la escena guardada al terminar. **Construir Solo Nivel 1** también incluye el encuentro al regenerar el nivel completo.
