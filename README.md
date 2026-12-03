# Ecos de la Cripta

Proyecto de videojuego 3D desarrollado en Unity. Incluye menú, instrucciones y un nivel de seis criptas con enemigos, trampas, mejoras, un guardián de ataque predictivo y un jefe final.

## El último eco: relato y cierre de la aventura

La cripta se construyó para proteger a los muertos. Su guardián, incapaz de dejarlos partir, convirtió el refugio en una prisión. El jugador es un custodio que escucha sus voces y desciende para romper los sellos. Derrotar a las almas del osario rompe su corrupción: sus ecos ascienden y, más adelante, ofrecen su protección al restaurar la Égida en el altar AR.

Al pulsar **Jugar desde MainMenu**, un prólogo de tres páginas presenta la misión. **Espacio**, Continuar y Omitir historia permiten avanzar o saltarlo; **Esc** lo omite. El prólogo pausa el combate y restaura los controles y la perspectiva al terminar. Los reintentos no repiten la introducción. Entrar directamente en Level1 desde el editor permite probar el encuentro sin pasar por el prólogo.

Cada sala descubierta muestra un mensaje breve sin pausar la acción. El minimapa revela únicamente las salas visitadas; blanco indica la posición del jugador, cian la sala actual, dorado una sala despejada y rojo un sello aún cerrado. La letra **A** aparece al descubrir el pasillo del altar. No muestra enemigos ni revela salas a distancia. El punto de reintento del pacto recupera el mapa anterior al jefe.

La muerte del jefe inicia un desenlace de ocho segundos: la cámara se abre, las almas ascienden y se ilumina una salida. **Espacio o Esc** permiten saltarlo tras el primer instante. A continuación aparecen el epílogo, el puntaje, los créditos del equipo y los botones de encuesta, menú y nueva partida. El HUD de combate se oculta y la tecla R no interrumpe el desenlace ni una encuesta abierta.

La evaluación integrada conserva las 18 preguntas de GUESS-18 y su exportación CSV. La nueva suite recorre todas las preguntas sin guardar respuestas ficticias. Usa **Ecos de la Cripta > Validar relato, minimapa y desenlace**, fuera de Play Mode y con la escena guardada. El reporte y las capturas se generan en Temp; las evidencias de cierre se conservan localmente en Entregables/Cierre. La narrativa, el mapa y el epílogo se construyen desde HUDController al iniciar, por lo que también aparecen al regenerar el nivel con LevelBuilder.

La encuesta usa Liberation Sans, una fuente dinámica incluida con los recursos oficiales de TextMesh Pro. Su licencia SIL Open Font License se conserva junto al archivo en Assets/Resources/SurveyFonts. Los textos de respuesta usan tamaño 20 y botones ampliados para mantener su legibilidad en ventanas reducidas.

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
| Interactuar con el altar del ritual AR | E |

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

Los doce enemigos clásicos también tienen límites de sala. Solo detectan al jugador al entrar en su encuentro y tenerlo a la vista; al salir, cortan la persecución y regresan a patrullar. Los ataques requieren visión directa, por lo que los muros y sellos cerrados bloquean la detección y el disparo. El guardián predictivo sigue su circuito, pero solo carga y dispara hacia un jugador visible dentro de su arena. **Ecos de la Cripta > Validar límites y persecución por salas** comprueba estos casos y guarda el resultado en Temp/EnemyRoomValidation.txt.

Hay una poción **VIDA +2** en el pasillo entre la sala de los tres enemigos difíciles y la arena del Guardián de Trayectoria. Se recoge al pasar por encima y recupera hasta dos puntos, sin superar la vida máxima. El nivel tiene nueve mejoras en total.

Ejecuta **Ecos de la Cripta > Validar enjambre de almas** fuera de Play Mode y con la escena guardada para verificar conteos, patrulla, persecución, reagrupamiento, proyectiles, puntaje y apertura del sello. El resultado queda en `Temp/SoulFlockValidation.txt`; las capturas de patrulla y persecución, en `Temp/SoulFlock.png` y `Temp/SoulFlockChase.png`. La prueba vuelve a abrir la escena guardada al terminar. **Construir Solo Nivel 1** también incluye el encuentro al regenerar el nivel completo.

## Ritual AR: la Égida de las Almas (Laboratorio 09)

Tras derrotar al Guardián de Trayectoria, el altar del pasillo final invita a pulsar **E**. El juego se pausa y muestra un sello original y un desafío de seis dígitos. En el complemento Android, introduce ese desafío, enfoca el sello del monitor, memoriza el orden de SOL / LUNA / ECO y repítelo con los tres botones. El escudo se restaura y la app entrega ocho dígitos para canjear en el altar de PC.

El pasillo del altar tiene su propia pista tranquila, **PactoAlmas**, que sustituye al ambiente de tensión después de derrotar al Guardián de Trayectoria y continúa durante la pausa del ritual. La música del jefe final solo comienza al entrar en su arena. Al vencerlo suena **AlmasLibres**, una melodía de celebración en re mayor a 108 BPM; acompaña el desenlace, el epílogo y los créditos. Volver al menú recupera su ambiente habitual. El director persistente toma el límite de la arena desde la escena del nivel, conservando la reproducción del menú sin heredar límites antiguos. Las pistas originales del pacto y de victoria se pueden regenerar con Tools/create_pact_music.py y Tools/create_victory_music.py. **Ecos de la Cripta > Validar música del pacto y jefe** comprueba estas transiciones desde MainMenu; el resultado queda en Temp/PactMusicValidation.txt.

El canje abre el sello final y equipa una Égida que absorbe tres impactos. Los impactos simultáneos comparten un breve intervalo de protección. Las runas alrededor del héroe y el indicador del HUD muestran las cargas restantes. Si mueres después del ritual, **R** o Reintentar te devuelven al pasillo final con el escudo restaurado, conservando el puntaje y las bajas anteriores al pacto. Los enemigos de la arena final se reinician. Este punto de reintento dura durante la sesión; volver al menú o cerrar el juego inicia una aventura nueva.

La app móvil y el juego de PC comparten el protocolo de códigos y las reglas del ritual. No necesitan red, cuentas ni un servidor. El intercambio es manual y sirve para vincular el desafío de la demostración; no pretende ofrecer protección contra trampas. Un código de otra partida no sirve y una recompensa ya canjeada no recarga el escudo.

El reconocimiento usa **Vuforia 11.4.4 e Image Target**, con el mismo PNG que muestra PC, no un QR ni una captura arbitraria del nivel. Al perder el seguimiento, la app oculta el modelo y detiene la secuencia sin borrar los aciertos. Las tres runas permanecen bloqueadas hasta terminar la demostración de la secuencia. La imagen está generada por `Tools/create_ritual_marker.py` y contiene detalles asimétricos para el seguimiento.

El proyecto Android se encuentra en **ARCompanion** y usa **Unity 6000.6.0f1**. El juego de PC conserva **6000.3.15f1** y no incorpora el SDK móvil de Vuforia. Consulta `ARCompanion/README.md` para preparar las dependencias locales y crear el APK. La licencia y el paquete de Vuforia (más de 100 MB) están excluidos de Git, al igual que cachés y entregables.

En Unity PC, **Ecos de la Cripta > Validar ritual AR y escudo** prueba el canje, la pausa, la primera persona, los tres impactos, el punto de reintento y la victoria final. **Demostrar altar AR (Play Mode)** prepara solo en el editor un recorrido ya completado hasta el altar para probar con el celular; no entrega un código de recompensa ni omite el ritual. La captura del altar y el informe se guardan en `Temp/RitualPC.png` y `Temp/RitualValidation.txt`.
