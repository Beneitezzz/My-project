# Spec: Expansión de la tienda (anexar los locales vecinos)

**Fecha:** 2026-07-20
**Scope:** Permitir que el jugador agrande su ferretería anexando los dos locales que la flanquean (`Ruina_SO` al oeste, `Ruina_SE` al este). Se despeja un vano tapiado en la pared medianera, pagando con plata, de noche. El local vecino pasa a ser más superficie de la misma tienda.

**Excluido de esta iteración (specs propios):**
- **Exploración / loot:** qué se encuentra en las ruinas del norte y cómo se recoge. La expansión solo consume plata.
- **Ítems raros y misiones de NPC:** el material raro que vale más y el NPC que viene a pedirlo son un sistema de pedidos aparte.
- **Saqueadores y desbloqueo de Zona 2:** sin relación con esta feature.
- **Persistencia:** el juego no tiene sistema de guardado; la expansión se pierde al reiniciar, igual que el resto del estado.
- **Limpieza / renovación del local anexado:** al despejar, el espacio queda usable de una. No hay mecánica de limpiar escombros.

---

## Resumen

Hoy la ferretería tiene un tamaño fijo (X 15–25, Z −8–0) y el jugador no tiene forma de crecer en superficie. Esta feature agrega la progresión espacial clásica del tycoon, resuelta con el **patrón de secciones selladas**: el edificio vecino ya existe completo en la escena, pero un **vano tapiado** en la pared medianera bloquea el paso. El jugador lo ve todas las noches mientras repone; cuando junta la plata, lo interactúa, paga, y el tapiado desaparece.

Se eligió este patrón sobre el de "crecer sobre una parcela vacía" porque: es temáticamente perfecto en post-apo (despejar escombros para reconquistar el local de al lado), es mucho más simple técnicamente (nada de mover paredes ni re-encajar techos en runtime), y **encaja con el loop que ya existe** — se construye solo de noche y el NavMesh se re-hornea al amanecer.

La feature **no inventa mecánicas**: reusa la regla "solo con la tienda cerrada" (`ManejadorCartel.tiendaAbierta`), el cobro (`ManejadorDinero`), el raycast de interacción (`MovimientoJugador`) y el rebake al amanecer (`RehorneadorNavMesh`).

---

## Modelo

```
NOCHE (tienda cerrada) → el jugador mira el vano tapiado de la medianera e interactúa
   → ExpansionLogica evalúa: ¿tienda cerrada? ¿alcanza la plata?
   → si OK: ManejadorDinero.Gastar(precio) cobra, y el tapiado se desactiva
   → el jugador entra al local vecino y pone estanterías esa misma noche
AMANECER → OnAmanecer → RehorneadorNavMesh re-hornea
   → el NavMesh conecta el sector nuevo → los clientes ya caminan hasta esas estanterías
```

**Reglas:**
- Se expande **solo con la tienda cerrada**, misma regla que toda la construcción. No hay excepciones nuevas.
- **Cualquier orden**: se puede anexar primero el este o primero el oeste.
- **Una sola entrada a la calle.** El sello está en la medianera interior, no en la fachada del vecino: los clientes siguen entrando por la puerta de siempre y ahora recorren también el sector nuevo. La fachada del vecino queda tapiada de forma puramente decorativa.
- El local anexado queda **usable de inmediato** (estructuralmente sano, solo vacío).

---

## Componentes

### 1. `ExpansionLogica` (C# puro) — assembly `Sistemas`, testeable

**Responsabilidad:** decidir si se puede expandir y, si no, por qué.

```csharp
public enum ResultadoExpansion { Ok, TiendaAbierta, PlataInsuficiente }

public static class ExpansionLogica
{
    public static ResultadoExpansion Evaluar(bool tiendaAbierta, float dinero, float precio)
    {
        if (tiendaAbierta) return ResultadoExpansion.TiendaAbierta;
        if (dinero < precio) return ResultadoExpansion.PlataInsuficiente;
        return ResultadoExpansion.Ok;
    }
}
```

Sin dependencias de Unity. Sigue el patrón de `GameClockLogic`, `SeleccionLogica` y `ReaccionPrecioLogica`.

No hace falta un caso "ya expandido": al despejarse, el `VanoTapiado` se desactiva y deja de ser alcanzable por el raycast.

### 2. `MonederoLogica` (C# puro) — assembly `Sistemas`, testeable

**Responsabilidad:** la regla de si un gasto es válido para un saldo dado.

```csharp
public static class MonederoLogica
{
    public static bool PuedeGastar(float saldo, float cantidad)
    {
        if (cantidad < 0f) return false;
        return saldo >= cantidad;
    }
}
```

**Por qué separada del MonoBehaviour — restricción real de assemblies:** `Tests.EditMode` es un `.asmdef` que referencia solo `GameClock` y `Sistemas`, y en Unity **un assembly con `.asmdef` no puede referenciar `Assembly-CSharp`** (la asamblea por defecto). Como `ManejadorDinero.cs` vive en la raíz de `Assets/`, está en `Assembly-CSharp` y **no es alcanzable desde los tests**. Poniendo la regla en `Sistemas` sí se testea, y el MonoBehaviour queda como cableado fino. Es el mismo patrón que ya usás con `GameClockLogic`/`GameClock` y `ReaccionPrecioLogica`/`GloboReaccion`.

### 3. `ManejadorDinero.Gastar(float): bool` — método nuevo

**Responsabilidad:** aplicar el gasto, delegando la regla en `MonederoLogica`.

**Por qué se agrega:** hoy `ManejadorDinero` solo tiene `SumarVenta()`, y `TiendaVirtual` descuenta tocando el campo público directo (`economia.dineroActual -= datos.precio`). Si la expansión copia ese patrón, la misma regla queda en dos lugares — y en tres cuando aparezca el próximo gasto. Un solo método evita que alguien reste plata sin verificar o la deje negativa.

```csharp
public bool Gastar(float cantidad)
{
    if (!MonederoLogica.PuedeGastar(dineroActual, cantidad)) return false;
    dineroActual -= cantidad;
    Debug.Log($"Gasto: -${cantidad}. Total en caja: ${dineroActual}");
    return true;
}
```

(`Sistemas` tiene `autoReferenced: true`, así que `Assembly-CSharp` lo ve sin configurar nada.)

### 4. `TiendaVirtual` — usar `Gastar` (refactor acotado)

En `ComprarMejora`, reemplazar el chequeo y la resta manual (líneas 22–25) por el método nuevo:

```csharp
if (economia.Gastar(datos.precio))
{
    panelPC.SetActive(false);
    Cursor.lockState = CursorLockMode.Locked;
    Cursor.visible = false;

    if (constructor != null) constructor.IniciarConstruccion(datos);
}
else
{
    Debug.Log("No tenés plata. Dinero actual: " + economia.dineroActual + " - Precio: " + datos.precio);
}
```

El chequeo de tienda abierta que ya tiene arriba **no se toca**. Solo cambia de dónde sale la regla del cobro.

*(Matiz: no es 100% idéntico en un borde. `MejoraData.precio` es un `public float` sin validar; con un precio **negativo** el código viejo (`dineroActual >= precio`) pasaba y **sumaba** plata al restar un negativo. El nuevo lo rechaza vía `PuedeGastar`. Es una mejora, no una regresión — anotado para que nadie lo trate como bug.)*

### 5. `VanoTapiado` (MonoBehaviour nuevo) — assembly `Assembly-CSharp`

**Responsabilidad:** el punto de interacción del vano. Va sobre el objeto que **bloquea** el paso (la puerta tapiada y cualquier escombro que la acompañe); al despejarse se desactiva a sí mismo, abriendo el paso.

```csharp
public class VanoTapiado : MonoBehaviour
{
    [Tooltip("Cuánto cuesta despejar este vano")]
    public float precio = 2000f;

    public void Interactuar()
    {
        bool abierta = ManejadorCartel.Instancia != null && ManejadorCartel.Instancia.tiendaAbierta;
        float dinero = ManejadorDinero.Instancia != null ? ManejadorDinero.Instancia.dineroActual : 0f;

        ResultadoExpansion resultado = ExpansionLogica.Evaluar(abierta, dinero, precio);
        switch (resultado)
        {
            case ResultadoExpansion.Ok:
                break;
            case ResultadoExpansion.TiendaAbierta:
                Debug.Log("No podés expandirte con la tienda abierta. Cerrá primero.");
                return;
            case ResultadoExpansion.PlataInsuficiente:
                Debug.Log($"No te alcanza: necesitás ${precio} y tenés ${dinero}.");
                return;
            default:
                Debug.LogWarning($"Expansión rechazada por un motivo no contemplado: {resultado}.");
                return;
        }

        // Guarda de null también acá: si el singleton falta y el precio quedó en 0,
        // Evaluar devuelve Ok y sin esta guarda se caería con NullReferenceException.
        if (ManejadorDinero.Instancia != null && ManejadorDinero.Instancia.Gastar(precio))
        {
            Debug.Log($"Local anexado por ${precio}. Al amanecer los clientes van a poder entrar.");
            gameObject.SetActive(false);
        }
        else
        {
            // Si llegamos acá, Evaluar dijo que se podía pero el cobro falló: o falta el
            // ManejadorDinero, o el precio es inválido (negativo). Sin este aviso el vano
            // quedaría mudo y parecería que la interacción no anda.
            Debug.LogWarning($"No se pudo cobrar la expansión (precio ${precio}). ¿Falta el ManejadorDinero, o el precio es inválido?");
        }
    }
}
```

### 6. `MovimientoJugador` — rama de interacción

En el raycast (donde ya detecta caja / estantería / cartel / PC / cama), agregar la rama del vano, **mismo patrón que la `Cama`**:

```csharp
VanoTapiado vano = choque.collider.GetComponentInParent<VanoTapiado>();
if (vano != null)
{
    vano.Interactuar();
    return;
}
```

---

## Flujo de datos

```
Jugador mira el vano + interactúa → MovimientoJugador detecta VanoTapiado → Interactuar()
  → ExpansionLogica.Evaluar(tiendaAbierta, dinero, precio)
      → TiendaAbierta / PlataInsuficiente: avisa por log y corta (no cobra)
      → Ok: ManejadorDinero.Gastar(precio) → descuenta
          → gameObject.SetActive(false) → desaparece visual + collider → paso abierto
  → (esa noche) el jugador construye estanterías en el sector nuevo (SistemaConstruccion no tiene límites de área)
  → AMANECER → RehorneadorNavMesh.Rehornear() → el NavMesh incorpora el sector nuevo
```

---

## Consecuencias sobre el nivel y el arte

Esta feature **modifica decisiones del spec del nivel** (`2026-07-19-diseno-nivel-mapa-ciudad-design.md`):

- **`Ruina_SO` y `Ruina_SE` dejan de ser ruinas explorables** y pasan a ser **locales sellados anexables**. Se visten como edificios **sanos**: `Wall` completas, `Floor_Standard`, techo con un `Floor_SquareLarge` arriba, fachada a la calle tapiada (decorativa).
- **Se eliminan `LootPoint_SO` y `LootPoint_SE`**; el loot queda solo en la fila norte.
- **La fila norte (`Ruina_NO`, `N2`, `N3`) son las ruinas explorables**: paredes rotas (`Wall_Broken`, `Wall_Overgrown`), pisos con agujeros (`Floor_Hole_*`), sin techo, con vegetación.
- **Lenguaje visual (contrato con el jugador):** *techo + paredes completas + puerta tapiada* = local que puedo reclamar. *Sin techo + roto + vegetación* = ruina para lootear y nada más.
- En la **medianera interior** de cada lado va un vano con la pieza `Doors_RoundArch_Covered` (o `Doors_GothicArch_Covered`) y su collider — ese objeto lleva el `VanoTapiado`.

---

## Manejo de errores / casos borde

- **Tienda abierta:** rechazado en `ExpansionLogica`, avisa por log, no cobra.
- **Plata insuficiente:** rechazado antes de cobrar. `Gastar` vuelve a verificar, así que aunque alguien llamara mal, no puede quedar negativa.
- **Cantidad negativa:** `Gastar` la rechaza explícitamente.
- **Ya expandido:** el `VanoTapiado` se desactivó, el raycast no lo alcanza. No hay doble cobro.
- **Singletons null:** `ManejadorCartel.Instancia` y `ManejadorDinero.Instancia` se consultan con guarda; si faltan, se trata como tienda cerrada / plata 0 y no rompe.
- **Clientes durante la noche:** nadie queda atrapado del otro lado al abrirse el vano. *(Ojo con el porqué: no es que no haya spawn — `GeneradorClientes` solo cancela el `InvokeRepeating` en `OnAnochecer`, así que si cerrás a mano a media tarde los clientes siguen apareciendo y se van a `PasearPorFuera`. Lo que protege es que el NavMesh no se re-hornea hasta el amanecer, así que el hueco recién abierto todavía no es transitable.)*
- **NavMesh:** hasta el amanecer el sector nuevo puede no estar conectado. Es intencional: se construye de noche y recién al día siguiente entran clientes.

---

## Tests

**EditMode (C# puro, assembly `Tests.EditMode`):**

| Test | Acción | Esperado |
|---|---|---|
| `Evaluar_TiendaAbierta_Rechaza` | `Evaluar(true, 9999, 100)` | `TiendaAbierta` |
| `Evaluar_SinPlata_Rechaza` | `Evaluar(false, 50, 100)` | `PlataInsuficiente` |
| `Evaluar_CerradaYConPlata_Permite` | `Evaluar(false, 100, 100)` | `Ok` (el borde exacto alcanza) |
| `PuedeGastar_SaldoSuficiente_True` | `PuedeGastar(500, 200)` | `true` |
| `PuedeGastar_SaldoExacto_True` | `PuedeGastar(200, 200)` | `true` (el borde exacto alcanza) |
| `PuedeGastar_SaldoInsuficiente_False` | `PuedeGastar(100, 200)` | `false` |
| `PuedeGastar_CantidadNegativa_False` | `PuedeGastar(500, -50)` | `false` |

**No cubierto por unitario (se verifica en Play Mode):**
- Que `ManejadorDinero.Gastar()` efectivamente descuente del saldo: es un MonoBehaviour en `Assembly-CSharp`, fuera del alcance de `Tests.EditMode` por la restricción de assemblies. La **regla** sí está testeada vía `MonederoLogica`.
- La interacción real por raycast sobre el vano.
- Que al despejar se abra el paso y el jugador pueda caminar al local vecino.
- Que al amanecer el NavMesh conecte y los clientes lleguen a las estanterías del sector nuevo.

**Criterio de "hecho":**
1. Los tests EditMode existentes siguen verdes + los nuevos.
2. Play Mode: de noche, interactuar el vano con plata suficiente cobra y abre el paso; con la tienda abierta no hace nada; sin plata no cobra.
3. Tras dormir, un cliente entra por la puerta de siempre y llega a una estantería puesta en el sector anexado.
4. Comprar mejoras desde la PC sigue funcionando igual que antes (refactor sin cambio de comportamiento).

---

## Lo que Matías arma en el Editor

- En la **medianera** entre la ferretería y cada local vecino, dejar un **vano** en la pared y poner ahí la pieza **`Doors_*_Covered`** con su collider.
- Agregarle a ese objeto el componente **`VanoTapiado`** y setear el **precio** en el Inspector (sugerencia de arranque: **oeste más barato que este**, para que haya progresión; los valores exactos se tunean jugando).
- Vestir `Ruina_SO` y `Ruina_SE` como **locales sanos** (paredes completas, piso, techo) y quitarles sus `LootPoint`.
- Verificar que el piso del local vecino esté al mismo nivel que el de la tienda, para que el NavMesh conecte al re-hornear.

---

## Checklist final

- [ ] Tests EditMode de `ExpansionLogica` y `Gastar` pasan, sumados a los existentes.
- [ ] Con la tienda abierta, interactuar el vano no hace nada (avisa por log).
- [ ] Sin plata suficiente, no cobra ni abre.
- [ ] Con la tienda cerrada y plata, cobra el monto exacto y el paso se abre.
- [ ] El jugador entra al local anexado y puede construir estanterías ahí esa misma noche.
- [ ] Tras dormir, los clientes llegan a las estanterías del sector nuevo.
- [ ] Comprar mejoras desde la PC funciona igual que antes.
- [ ] Los dos vanos (oeste y este) funcionan de forma independiente y en cualquier orden.

---

## Relacionado (fuera de scope)

- **Exploración / loot:** el loot de la fila norte alimenta el stock; complementa al proveedor pero no se usa para expandirse.
- **Ítems raros + misiones de NPC:** sistema de pedidos, su propio spec.
- **Saqueadores + defensa** y **desbloqueo de Zona 2**: features hermanas del nivel.
- **Persistencia / guardado:** cuando exista, la expansión es de lo primero que hay que serializar.
- Continúa el modelo día/noche de `2026-07-19-dormir-para-avanzar-design.md` y el nivel de `2026-07-19-diseno-nivel-mapa-ciudad-design.md`.
