# Roadmap — Ferretería Post-Apocalíptica

**Fecha:** 2026-05-27
**Motor:** Unity 6 | Primera persona | NavMesh | Input System nuevo

Documento de referencia para el desarrollo del juego. Las features están ordenadas de mayor a menor impacto en el gameplay. Cada bloque es independiente: podés elegir cualquier feature, ver qué necesita y arrancar.

---

## Estado Actual (Base)

Lo que ya existe y sobre lo que construimos todo:

| Sistema | Scripts | Estado |
|---|---|---|
| Movimiento jugador (FP) | `MovimientoJugador.cs` | ✅ |
| Interacción (raycast) | `MovimientoJugador.cs` | ✅ |
| Estanterías | `Estanteria.cs` | ✅ |
| IA de clientes | `IA_Cliente.cs`, `GeneradorClientes.cs` | ✅ |
| Economía básica | `ManejadorDinero.cs`, `ControladorTienda.cs` | ✅ |
| Apertura/cierre tienda | `ManejadorCartel.cs` | ✅ |
| Sistema de construcción | `SistemaConstruccion.cs` | ✅ |
| Compra de mejoras (PC) | `TiendaVirtual.cs`, `ManejadorMejoras.cs` | ✅ |
| Datos de ítems | `ItemData.cs` (ScriptableObject) | ✅ |
| Datos de mejoras | `MejoraData.cs` (ScriptableObject) | ✅ |

---

## ⬛ CRÍTICO — Sin esto no hay juego

### 1. Ciclo Día/Noche

**Qué hace el jugador:** El tiempo avanza en tiempo real acelerado. De día la tienda puede estar abierta. Al anochecer, el cartel se apaga automáticamente y los clientes dejan de llegar. La noche es para gestionar stock, crafting y preparar el próximo día.

**Scripts a crear:**
- `GameClock.cs` — Singleton. Maneja tiempo del juego (hora actual, velocidad). Expone un evento `OnHoraCambio` y flags `EsDeDia` / `EsDeNoche`.

**Scripts a modificar:**
- `GeneradorClientes.cs` — Suscribirse a `GameClock.OnHoraCambio`. Solo spawnear clientes si `EsDeDia`.
- `ManejadorCartel.cs` — Llamar `AlternarTienda(false)` automáticamente al anochecer.

**Flujo de datos:**
```
GameClock → evento OnHoraCambio
    ├── GeneradorClientes: pausar/reanudar spawn
    ├── ManejadorCartel: cerrar tienda al anochecer
    └── (futuro) SistemaEventos: disparar eventos nocturnos
```

**Complejidad:** Baja. El clock es un Singleton simple; lo difícil es el arte (luz direccional + skybox interpolado).

---

### 2. Sistema de Precios Dinámicos

**Qué hace el jugador:** Desde la PC, puede ajustar el precio de venta de cada producto. Si pone el precio muy alto, los clientes sin plata se van. Si lo pone bajo, vende más rápido pero gana menos. La demanda base fluctúa según cuánto se vendió recientemente.

**Scripts a modificar:**
- `ItemData.cs` — Agregar `precioBase: float`, `factorDemanda: float` (default 1.0), `precioActual` (calculado).
- `IA_Cliente.cs` — Antes de comprar, comparar `datosProducto.precioActual` contra un `presupuestoMaximo` del cliente. Si excede, irse sin comprar.
- `Estanteria.cs` — Al vender, llamar `ItemData.RegistrarVenta()` para actualizar el factor de demanda.

**Scripts a crear:**
- `ManejadorPrecios.cs` — Lógica de fluctuación de demanda: cada X ventas del mismo ítem, subir `factorDemanda`; si no se vende en Y días, bajarlo.

**Flujo de datos:**
```
Venta en Estanteria → ItemData.RegistrarVenta()
    → ManejadorPrecios recalcula factorDemanda
    → ItemData.precioActual = precioBase * factorDemanda * ajusteJugador
    → IA_Cliente compara precioActual vs. presupuestoMaximo
```

**Complejidad:** Media. La fluctuación de demanda requiere calibración de valores para que se sienta natural.

---

### 3. UI de Stock e Inventario

**Qué hace el jugador:** Al abrir la PC, puede ver un panel de gestión: stock actual de cada estantería, ingresos del día, alertas de productos sin stock, y el precio actual de cada ítem (editable).

**Scripts a crear:**
- `UIGestion.cs` — Panel en la PC que lista todas las `Estanteria` de la escena, muestra `cantidadActual/capacidadMaxima`, `necesitaReposicion`, y `precioActual`. Permite editar `ajusteJugador` del precio.
- `ResumenDiario.cs` — Acumulador: al final del día registra ventas totales, ítem más vendido, ganancia neta. Se muestra en la PC y al empezar el nuevo día.

**Scripts a modificar:**
- `ManejadorDinero.cs` — Agregar `ventasHoy: float`, `historialDiario: List<ResumenDia>` (clase de datos simple: fecha, totalVentas, itemMasVendido).

**Complejidad:** Media. Es principalmente UI; la lógica ya existe en los otros scripts.

---

## 🟧 ALTO IMPACTO — Profundidad y mundo vivo

### 4. Tipos de Clientes y Personalidades

**Qué hace el jugador:** Los clientes ya no son todos iguales. Un Constructor busca clavos y tornillos en cantidad. Un Sobreviviente necesita lo más barato. Un Mercader quiere comprar al por mayor. Un Saqueador puede robar si el precio es demasiado alto.

**Scripts a crear:**
- `TipoCliente.cs` — Enum: `Sobreviviente`, `Constructor`, `Mercader`, `Saqueador`, `Miliciano`.
- `ClienteData.cs` (ScriptableObject) — Define por tipo: `presupuestoMin/Max`, `itemsPreferidos: ItemData[]`, `toleranciaPrecios: float`, `probabilidadRobo: float`.

**Scripts a modificar:**
- `IA_Cliente.cs` — Agregar `TipoCliente tipo` y `ClienteData datos`. Cambiar comportamiento de `DecidirQueHacer()` según tipo: el Mercader compra múltiples ítems, el Saqueador se lleva el ítem sin pasar por caja (simular robo) si `precioActual > tolerancia`.
- `GeneradorClientes.cs` — Spawnear tipos según tabla de probabilidad (configurable en Inspector). En el futuro, la tabla cambia según facciones y eventos.

**Complejidad:** Media. Requiere ajustar `IA_Cliente` que ya tiene cierta complejidad.

---

### 5. Sistema de Facciones

**Qué hace el jugador:** Construye reputación con 3-4 facciones del mundo. Vender barato a civiles sube reputación con Civiles Libres. Vender armas y herramientas de combate sube reputación con la Milicia. Alta reputación con una facción trae beneficios; baja reputación puede traer ataques o boicots.

**Scripts a crear:**
- `FaccionData.cs` (ScriptableObject) — Nombre, descripción, color de UI, `reputacionActual: float (-100 a 100)`, `itemsFavoritos: ItemData[]`, `beneficioAlta: string`, `consecuenciaBaja: string`.
- `FactionManager.cs` — Singleton. Maneja todas las facciones. Expone `ModificarReputacion(FaccionData, float delta)` y evento `OnReputacionCambio`.

**Scripts a modificar:**
- `ManejadorDinero.cs` → `SumarVenta()` notifica a `FactionManager` qué ítem se vendió y a qué tipo de cliente.
- `GeneradorClientes.cs` — El tipo de cliente que llega tiene mayor probabilidad si la reputación con su facción es alta.

**Flujo de datos:**
```
Venta → ManejadorDinero → FactionManager.ModificarReputacion()
    → evento OnReputacionCambio
        ├── GeneradorClientes: ajustar tabla de spawn
        ├── ManejadorPrecios: proveedores dan descuento si rep > 50
        └── (futuro) SistemaEventos: disparar ataque si rep < -50
```

**Complejidad:** Media-Alta. El FactionManager en sí es simple; el impacto en otros sistemas es lo que hay que calibrar.

---

### 6. Exploración del Mundo Exterior

**Qué hace el jugador:** Desde una puerta del local, puede salir a zonas del mapa (fábrica abandonada, supermercado en ruinas, etc.). Tiene una mochila con espacio limitado. Recolecta materiales interactuando con objetos del escenario. El `GameClock` sigue corriendo: si no volvés antes de anochecer, los peligros aumentan.

**Scripts a crear:**
- `InventarioMochila.cs` — Lista de `(ItemData, int)` con capacidad máxima (slots). Extiende `InventarioJugador.cs` existente agregando soporte para múltiples ítems y límite de slots.
- `ObjetoRecolectable.cs` — Componente que van los objetos del mundo exterior. Define qué ítem da, cantidad, y si necesita herramienta para recogerse.
- `ZonaExploracion.cs` — Define peligros (nivel de radiación, enemigos, etc.), lista de objetos recolectables y punto de salida.

**Scripts a modificar:**
- `MovimientoJugador.cs` — Al interactuar con un `ObjetoRecolectable`, llamar a `InventarioMochila.AgregarItem()`.
- `GameClock.cs` — Exponer evento `OnAnochecer` que `ZonaExploracion` escucha para aumentar peligro.

**Complejidad:** Alta. Requiere diseño de escenas adicionales y sistema de transición entre escenas (o áreas).

---

### 7. Sistema de Crafting / Salvamento

**Qué hace el jugador:** En el taller (nueva área del local), coloca materiales en una mesa de trabajo y fabrica ítems vendibles. Ej: 5 varillas de metal + 2 tornillos = 1 Llave inglesa (vale más que los materiales por separado). La fabricación toma tiempo de juego.

**Scripts a crear:**
- `RecetaCraft.cs` (ScriptableObject) — `materialesNecesarios: List<(ItemData, int)>`, `itemResultado: ItemData`, `cantidad: int`, `tiempoFabricacion: float`.
- `MesaCraft.cs` — Componente de la mesa de trabajo. El jugador deposita materiales del `InventarioMochila`, elige receta y confirma. Usa `GameClock` para avanzar el tiempo de fabricación.
- `UITaller.cs` — Panel que muestra recetas disponibles, materiales en stock y progreso de fabricación actual.

**Scripts a modificar:**
- `InventarioMochila.cs` — Agregar `QuitarItem(ItemData, int)` para consumir materiales al craftear.

**Complejidad:** Media. La lógica de recetas con ScriptableObjects es limpia; lo complejo es la UI del taller.

---

## 🟨 MEDIO — Escala del negocio

### 8. Personal / Empleados

**Qué hace el jugador:** Contratar sobrevivientes desde la PC. Cada empleado tiene un rol (Repositor, Cajero, Guardia) y un costo diario en dinero o recursos. El Repositor repone estanterías automáticamente. El Cajero procesa ventas sin que el jugador tenga que estar en caja. El Guardia reduce robos.

**Scripts a crear:**
- `EmpleadoData.cs` (ScriptableObject) — Nombre, rol, costo diario, stats (eficiencia, lealtad).
- `IA_Empleado.cs` — Extiende la base de `IA_Cliente` (NavMesh). Según rol, busca `Estanteria` con `necesitaReposicion` o se planta en el punto de atención.

**Scripts a modificar:**
- `ManejadorDinero.cs` — Descontar costo de empleados al final de cada día.
- `TiendaVirtual.cs` — Agregar sección "Contratar personal" al menú de la PC.

**Complejidad:** Media. El NavMesh y la IA base ya están; es reutilizar el patrón de `IA_Cliente`.

---

### 9. Órdenes por Encargo

**Qué hace el jugador:** Algunos NPCs entran con un pedido específico: "necesito 30 tornillos para el viernes". Aparece en la PC como orden pendiente. Si la cumplís a tiempo, recibís un pago mayor al precio de góndola. Si fallás, baja la reputación con su facción.

**Scripts a crear:**
- `OrdenEncargo.cs` — `ItemData itemPedido`, `int cantidad`, `float precioOfrecido`, `int diasLimite`, `FaccionData faccionCliente`.
- `SistemaOrdenes.cs` — Lista de órdenes activas. Expone `AgregarOrden()`, `CumplirOrden()`, `VencerOrden()`. Se conecta con `GameClock` para contar días.
- `UIOrdendes.cs` — Sección en la PC que lista órdenes activas con barra de tiempo.

**Scripts a modificar:**
- `IA_Cliente.cs` — Algunos clientes de tipo `Mercader` llegan con una `OrdenEncargo` en vez de comprar de góndola.
- `FactionManager.cs` — `SistemaOrdenes` notifica al cumplir o fallar una orden.

**Complejidad:** Media.

---

### 10. Expansión del Local

**Qué hace el jugador:** Desde la PC puede comprar la expansión de nuevas salas: Depósito (más espacio de almacenamiento), Taller (habilita crafting), Sección Eléctrica (nuevos ítems), etc. Cada sala se "construye" con una animación de tiempo y luego aparece en el mapa con sus puntos de construcción habilitados.

**Scripts a crear:**
- `SalaData.cs` (ScriptableObject) — Nombre, costo, tiempo de construcción, qué sistemas habilita, prefab de la sala.
- `ManejadorExpansion.cs` — Gestiona qué salas están desbloqueadas. Al comprar, inicia timer con `GameClock` y al terminar activa el prefab en escena.

**Scripts a modificar:**
- `TiendaVirtual.cs` — Agregar sección "Expandir local" al menú PC.
- `SistemaConstruccion.cs` — Solo habilitar zonas de construcción dentro de las salas desbloqueadas.

**Complejidad:** Media-Alta. Requiere diseño cuidadoso del mapa y los prefabs de salas.

---

## ⬜ FUTURO — Narrativa y mundo vivo

### 11. Historia Principal

Misiones encadenadas ligadas a las facciones. Las decisiones de a quién ayudás (Milicia vs. Civiles vs. Carroñeros) afectan el final del juego. Se implementa como un `SistemaHistoria.cs` con grafo de nodos de misión, cada nodo con condiciones de activación (reputación mínima, día mínimo, ítem entregado).

---

### 12. Eventos Aleatorios

Un `SistemaEventos.cs` con tabla de eventos ponderados que se disparan en momentos del `GameClock`. Ejemplos: ataque de saqueadores de madrugada, llegada de caravana comercial con ítems raros, tormenta de polvo que bloquea clientes por 1 día. Cada evento es un `EventoData` ScriptableObject con condiciones, efectos y texto narrativo.

---

### 13. Economía del Mundo

Las ventas masivas del jugador cambian el estado del mapa. Vender mucho material de construcción → aparecen edificios nuevos en el exterior. Vender muchas armas → más saqueadores en la zona. Implementado como un `EstadoMundo.cs` con contadores por categoría de ítem vendido, que `ManejadorDinero` actualiza en cada venta.

---

## Dependencias entre Features

```
GameClock (1)
    ├── requerido por: Exploración (6), Crafting (7), Órdenes (9), Expansión (10)
    └── mejora: Precios (2), Facciones (5), Eventos (12)

FactionManager (5)
    ├── requerido por: Órdenes (9), Historia (11), Eventos (12)
    └── alimentado por: Tipos de clientes (4), Precios (2)

InventarioMochila (6)
    └── requerido por: Crafting (7)

SistemaEventos (12)
    └── requerido por: Historia (11)
```

**Orden mínimo recomendado para un juego jugable:**
`1 (Clock) → 3 (UI) → 2 (Precios) → 4 (Tipos cliente) → 5 (Facciones) → 6 (Exploración) → 7 (Crafting)`
