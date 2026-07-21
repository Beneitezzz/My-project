# Expansión de la tienda · Plan de implementación

> **Para quien ejecute:** los pasos usan checkbox (`- [ ]`). Las Tasks 1–4 son código con ciclo de test donde aplica; la Task 5 es armado en el Editor y verificación en Play Mode, y la hace Matías (Sonic no toca el `.unity`).

**Objetivo:** que el jugador pueda anexar los locales vecinos (`Ruina_SO`, `Ruina_SE`) despejando un vano tapiado en la medianera, pagando con plata, de noche.

**Arquitectura:** dos piezas de lógica pura testeable en el assembly `Sistemas` (`MonederoLogica`, `ExpansionLogica`), un MonoBehaviour interactuable (`VanoTapiado`) que las orquesta, y una rama más en el raycast de `MovimientoJugador`. Se centraliza el cobro en `ManejadorDinero.Gastar()`, que `TiendaVirtual` también pasa a usar.

**Stack:** Unity 6 (`6000.4.0f1`), C#, NUnit (EditMode), assemblies `Sistemas` / `Assembly-CSharp` / `Tests.EditMode`.

## Restricciones globales

- **Restricción de assemblies (clave):** `Tests.EditMode` es un `.asmdef` que referencia solo `GameClock` y `Sistemas`. En Unity **un `.asmdef` no puede referenciar `Assembly-CSharp`**. Por eso toda lógica que deba testearse va en `Assets/Sistemas/`, y los MonoBehaviour de la raíz de `Assets/` quedan como cableado fino, verificado en Play Mode.
- `Sistemas` tiene `autoReferenced: true` → `Assembly-CSharp` lo ve sin configurar nada.
- **Estilo de tests de la casa:** `using NUnit.Framework;`, sin namespace, clase `<Cosa>Tests`, métodos `Metodo_Condicion_Resultado`, `Assert.AreEqual(esperado, actual)`, con comentario explicando el borde cuando no es obvio.
- **Correr los tests:** `Window ▸ General ▸ Test Runner ▸ pestaña EditMode ▸ Run All`.
- **La regla de negocio no se duplica:** nadie resta `dineroActual` a mano; todo gasto pasa por `ManejadorDinero.Gastar()`.
- Se expande **solo con la tienda cerrada** (`ManejadorCartel.Instancia.tiendaAbierta`), misma regla que el resto de la construcción.

## Estructura de archivos

| Archivo | Responsabilidad |
|---|---|
| `Assets/Sistemas/MonederoLogica.cs` *(nuevo)* | Regla pura: ¿es válido este gasto para este saldo? |
| `Assets/Sistemas/ExpansionLogica.cs` *(nuevo)* | Regla pura: ¿se puede expandir, y si no, por qué? |
| `Assets/Tests/EditMode/MonederoLogicaTests.cs` *(nuevo)* | Tests de `MonederoLogica`. |
| `Assets/Tests/EditMode/ExpansionLogicaTests.cs` *(nuevo)* | Tests de `ExpansionLogica`. |
| `Assets/ManejadorDinero.cs` *(modificar)* | Suma `Gastar()`, delegando la regla. |
| `Assets/TiendaVirtual.cs` *(modificar, líneas 22–40)* | Usa `Gastar()` en vez de restar a mano. |
| `Assets/VanoTapiado.cs` *(nuevo)* | El vano interactuable: consulta, cobra y se desactiva. |
| `Assets/MovimientoJugador.cs` *(modificar, tras línea 113)* | Rama del raycast para el vano. |

---

## Task 1: `MonederoLogica` (regla pura del gasto)

**Files:**
- Create: `Assets/Sistemas/MonederoLogica.cs`
- Test: `Assets/Tests/EditMode/MonederoLogicaTests.cs`

**Interfaces:**
- Consume: nada.
- Produce: `static bool MonederoLogica.PuedeGastar(float saldo, float cantidad)` — usado por `ManejadorDinero.Gastar()` en la Task 2.

- [ ] **Paso 1: Escribir el test que falla**

Crear `Assets/Tests/EditMode/MonederoLogicaTests.cs`:

```csharp
using NUnit.Framework;

public class MonederoLogicaTests
{
    [Test]
    public void PuedeGastar_SaldoSuficiente_True()
    {
        Assert.AreEqual(true, MonederoLogica.PuedeGastar(500f, 200f));
    }

    [Test]
    public void PuedeGastar_SaldoExacto_True()
    {
        // El borde exacto alcanza: gastar todo lo que tenés es válido.
        Assert.AreEqual(true, MonederoLogica.PuedeGastar(200f, 200f));
    }

    [Test]
    public void PuedeGastar_SaldoInsuficiente_False()
    {
        Assert.AreEqual(false, MonederoLogica.PuedeGastar(100f, 200f));
    }

    [Test]
    public void PuedeGastar_CantidadNegativa_False()
    {
        // Una cantidad negativa sumaría plata: se rechaza explícitamente.
        Assert.AreEqual(false, MonederoLogica.PuedeGastar(500f, -50f));
    }
}
```

- [ ] **Paso 2: Correr y verificar que falla**

Correr: `Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All`
Esperado: **error de compilación** — `MonederoLogica` no existe.

- [ ] **Paso 3: Implementación mínima**

Crear `Assets/Sistemas/MonederoLogica.cs`:

```csharp
// Regla pura de gasto. Vive en Sistemas para que los tests la alcancen
// (Tests.EditMode no puede referenciar Assembly-CSharp).
public static class MonederoLogica
{
    public static bool PuedeGastar(float saldo, float cantidad)
    {
        if (cantidad < 0f) return false;
        return saldo >= cantidad;
    }
}
```

- [ ] **Paso 4: Correr y verificar que pasan**

Correr: `Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All`
Esperado: los 4 tests nuevos en verde, y los existentes siguen verdes.

- [ ] **Paso 5: Commit**

```bash
git add Assets/Sistemas/MonederoLogica.cs Assets/Sistemas/MonederoLogica.cs.meta Assets/Tests/EditMode/MonederoLogicaTests.cs Assets/Tests/EditMode/MonederoLogicaTests.cs.meta
git commit -m "feat: MonederoLogica, regla pura de gasto + tests"
```

---

## Task 2: `ManejadorDinero.Gastar()` + `TiendaVirtual` lo usa

**Files:**
- Modify: `Assets/ManejadorDinero.cs` (agregar método tras `SumarVenta`, línea 28)
- Modify: `Assets/TiendaVirtual.cs:22-40`

**Interfaces:**
- Consume: `MonederoLogica.PuedeGastar(float, float)` de la Task 1.
- Produce: `bool ManejadorDinero.Gastar(float cantidad)` — usado por `VanoTapiado` en la Task 4.

**Nota:** sin tests unitarios nuevos. `ManejadorDinero` es un MonoBehaviour en `Assembly-CSharp`, fuera del alcance de `Tests.EditMode` (ver Restricciones globales). La **regla** ya quedó testeada en la Task 1; el descuento real se verifica en Play Mode (Task 5).

- [ ] **Paso 1: Agregar `Gastar` a `ManejadorDinero`**

En `Assets/ManejadorDinero.cs`, después del método `SumarVenta`:

```csharp
    public bool Gastar(float cantidad)
    {
        if (!MonederoLogica.PuedeGastar(dineroActual, cantidad)) return false;
        dineroActual -= cantidad;
        Debug.Log($"Gasto: -${cantidad}. Total en caja: ${dineroActual}");
        return true;
    }
```

- [ ] **Paso 2: Hacer que `TiendaVirtual` lo use**

En `Assets/TiendaVirtual.cs`, reemplazar el bloque de las líneas 22–40 (desde `if (economia.dineroActual >= datos.precio)` hasta el `else { ... }` inclusive) por:

```csharp
        if (economia.Gastar(datos.precio))
        {
            panelPC.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (constructor != null)
            {
                constructor.IniciarConstruccion(datos);
            }
        }
        else
        {
            Debug.Log("No tenés plata. Dinero actual: " + economia.dineroActual + " - Precio: " + datos.precio);
        }
```

El chequeo de tienda abierta de arriba (líneas 14–18) **no se toca**.

- [ ] **Paso 3: Verificar que compila y que los tests siguen verdes**

Volver a Unity, esperar la compilación. Consola sin errores rojos.
Correr: `Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All` → todo verde.

- [ ] **Paso 4: Commit**

```bash
git add Assets/ManejadorDinero.cs Assets/TiendaVirtual.cs
git commit -m "refactor: centralizar el cobro en ManejadorDinero.Gastar"
```

---

## Task 3: `ExpansionLogica` (regla pura de la expansión)

**Files:**
- Create: `Assets/Sistemas/ExpansionLogica.cs`
- Test: `Assets/Tests/EditMode/ExpansionLogicaTests.cs`

**Interfaces:**
- Consume: nada.
- Produce: `enum ResultadoExpansion { Ok, TiendaAbierta, PlataInsuficiente }` y `static ResultadoExpansion ExpansionLogica.Evaluar(bool tiendaAbierta, float dinero, float precio)` — usados por `VanoTapiado` en la Task 4.

- [ ] **Paso 1: Escribir el test que falla**

Crear `Assets/Tests/EditMode/ExpansionLogicaTests.cs`:

```csharp
using NUnit.Framework;

public class ExpansionLogicaTests
{
    [Test]
    public void Evaluar_TiendaAbierta_RetornaTiendaAbierta()
    {
        // Con la tienda abierta se rechaza aunque sobre la plata.
        Assert.AreEqual(ResultadoExpansion.TiendaAbierta, ExpansionLogica.Evaluar(true, 9999f, 100f));
    }

    [Test]
    public void Evaluar_CerradaSinPlata_RetornaPlataInsuficiente()
    {
        Assert.AreEqual(ResultadoExpansion.PlataInsuficiente, ExpansionLogica.Evaluar(false, 50f, 100f));
    }

    [Test]
    public void Evaluar_CerradaConPlataExacta_RetornaOk()
    {
        // El borde exacto alcanza: si tenés justo el precio, se puede.
        Assert.AreEqual(ResultadoExpansion.Ok, ExpansionLogica.Evaluar(false, 100f, 100f));
    }
}
```

- [ ] **Paso 2: Correr y verificar que falla**

Correr: `Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All`
Esperado: **error de compilación** — `ExpansionLogica` y `ResultadoExpansion` no existen.

- [ ] **Paso 3: Implementación mínima**

Crear `Assets/Sistemas/ExpansionLogica.cs`:

```csharp
// Motivo por el que una expansión se permite o se rechaza.
public enum ResultadoExpansion { Ok, TiendaAbierta, PlataInsuficiente }

// Regla pura de la expansión. No necesita caso "ya expandido": al despejarse,
// el VanoTapiado se desactiva y deja de ser alcanzable por el raycast.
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

- [ ] **Paso 4: Correr y verificar que pasan**

Correr: `Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All`
Esperado: los 3 tests nuevos en verde (7 nuevos en total con la Task 1), y los existentes siguen verdes.

- [ ] **Paso 5: Commit**

```bash
git add Assets/Sistemas/ExpansionLogica.cs Assets/Sistemas/ExpansionLogica.cs.meta Assets/Tests/EditMode/ExpansionLogicaTests.cs Assets/Tests/EditMode/ExpansionLogicaTests.cs.meta
git commit -m "feat: ExpansionLogica, regla pura de la expansión + tests"
```

---

## Task 4: `VanoTapiado` + rama en el raycast

**Files:**
- Create: `Assets/VanoTapiado.cs`
- Modify: `Assets/MovimientoJugador.cs` (insertar tras la línea 113, después del bloque de `Cama` y antes del comentario `// 4. COMPUTADORA (PC)`)

**Interfaces:**
- Consume: `ExpansionLogica.Evaluar(bool, float, float)` y `ResultadoExpansion` (Task 3); `ManejadorDinero.Gastar(float)` (Task 2); `ManejadorCartel.Instancia.tiendaAbierta` y `ManejadorDinero.Instancia` (ya existen).
- Produce: `void VanoTapiado.Interactuar()` — lo llama el raycast.

**Nota:** sin tests unitarios. Es un MonoBehaviour en `Assembly-CSharp`; toda la lógica que decide ya está testeada en las Tasks 1 y 3. Se verifica en Play Mode (Task 5).

- [ ] **Paso 1: Crear `VanoTapiado`**

Crear `Assets/VanoTapiado.cs`:

```csharp
using UnityEngine;

// El vano tapiado de la medianera. Va sobre el objeto que BLOQUEA el paso
// (la puerta tapiada y cualquier escombro que la acompañe): al despejarse
// se desactiva a sí mismo y con eso se abre el paso al local vecino.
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

- [ ] **Paso 2: Agregar la rama en el raycast**

En `Assets/MovimientoJugador.cs`, insertar **después de la línea 113** (el cierre del bloque de `Cama`) y **antes** del comentario `// 4. COMPUTADORA (PC)`:

```csharp
            // 3.6 Vano tapiado (expansión de la tienda)
            VanoTapiado vano = choque.collider.GetComponentInParent<VanoTapiado>();
            if (vano != null)
            {
                vano.Interactuar();
                return;
            }

```

- [ ] **Paso 3: Verificar que compila y que los tests siguen verdes**

Volver a Unity, esperar compilación. Consola sin errores rojos.
Correr: `Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All` → todo verde.

- [ ] **Paso 4: Commit**

```bash
git add Assets/VanoTapiado.cs Assets/VanoTapiado.cs.meta Assets/MovimientoJugador.cs
git commit -m "feat: VanoTapiado interactuable + rama en el raycast del jugador"
```

---

## Task 5: Armado en el Editor y verificación (Matías)

**Files:** la escena (`Assets/Scenes/SampleScene.unity`) — la toca Matías desde Unity.

- [ ] **Paso 1: Abrir el vano en la medianera oeste.** En la pared que separa la ferretería de `Ruina_SO`, dejar un hueco de puerta y poner ahí la pieza `Doors_RoundArch_Covered` (o `Doors_GothicArch_Covered`) con su collider, mirando hacia adentro de la tienda.
- [ ] **Paso 2:** Agregarle a ese objeto el componente **`VanoTapiado`** y setear **`precio`** en el Inspector (arrancá con un valor bajo, tipo `500`, para poder probarlo rápido; después lo subís).
- [ ] **Paso 3:** Repetir los pasos 1 y 2 en la medianera este (contra `Ruina_SE`), con un precio mayor.
- [ ] **Paso 4:** Confirmar que el piso del local vecino está al **mismo nivel** que el de la tienda (Y=0), para que el NavMesh conecte al re-hornear.
- [ ] **Paso 4b — BLOQUEANTE, arreglar antes de verificar (bug pre-existente):** `SistemaConstruccion.capaSuelo` está seteado a la capa **`Suelo`** (capa 3), pero **ningún objeto del proyecto está en esa capa** — todo está en `Default` (0) o `UI` (5). Como el fantasma de construcción se posiciona con `Physics.Raycast(..., capaSuelo)`, ese raycast nunca da hit y **no se puede colocar ninguna estantería, ni en la tienda ni en el local anexado**. Peor: `ComprarMejora` **ya cobró** antes de instanciar el fantasma y `CancelarConstruccion` no devuelve la plata. Arreglo: poner el `Piso` de la tienda **y** el del local anexado en la capa `Suelo`, o cambiar `capaSuelo` a `Default` en el Inspector. Sin esto, dos ítems del checklist son imposibles y el refactor de `TiendaVirtual` va a *parecer* roto.
- [ ] **Paso 4c — Verificar que el vano realmente corta el NavMesh:** el `NavMeshSurface` usa **Collect Objects = All** y **Use Geometry = Render Meshes**, así que **el NavMesh ya cubre el piso del local vecino desde antes de pagar**. Lo único que impide que entren los clientes es que la malla de la puerta tapiada recorte el NavMesh en el hueco. Horneá y **mirá el gizmo azul sobre el vano antes de expandir**: si queda un corredor caminable (porque la pieza tiene luz al ras del piso o es más angosta que el vano), los clientes van a entrar al local **sin que lo hayas pagado**, rompiendo toda la premisa. Si pasa, ensanchá/bajá la pieza o agregale un collider que tape el hueco completo.
- [ ] **Paso 5 — Verificación en Play Mode:**
  - Con la **tienda abierta**, mirar el vano e interactuar → no pasa nada, avisa por consola. **No descuenta plata.**
  - Cerrar la tienda. Con **plata insuficiente** → avisa y **no descuenta**.
  - Con **plata suficiente** → descuenta el monto exacto (mirá el HUD), el tapiado desaparece y **podés caminar al local vecino**.
  - Poner una **estantería** en el sector nuevo esa misma noche.
  - **Dormir** en la cama → al amanecer, un cliente entra por la puerta de siempre y **llega hasta la estantería del sector nuevo**.
  - Comprar una mejora desde la **PC** → sigue funcionando igual que antes (el refactor no cambió el comportamiento).
- [ ] **Paso 6:** Guardar la escena y commitear (`.unity` + los `.meta` nuevos).

---

## Verificación final

- [ ] Los tests EditMode existentes siguen verdes + los 7 nuevos (4 de `MonederoLogica`, 3 de `ExpansionLogica`).
- [ ] Con la tienda abierta el vano no hace nada y no cobra.
- [ ] Sin plata suficiente no cobra ni abre.
- [ ] Con tienda cerrada y plata, cobra el monto exacto y abre el paso.
- [ ] Se puede construir en el sector anexado esa misma noche.
- [ ] Tras dormir, los clientes llegan a las estanterías del sector nuevo.
- [ ] Comprar mejoras desde la PC funciona igual que antes.
- [ ] Los dos vanos funcionan independientes y en cualquier orden.

## Notas de ejecución

- **Ojo con el arte:** este plan asume que `Ruina_SO`/`Ruina_SE` ya están vestidas como **locales sanos sellados** (paredes completas, piso, techo) y que se les sacaron los `LootPoint`. Ese trabajo es parte del arte del exterior, no de este plan, pero el vano necesita una medianera donde apoyarse.
- Si aparece un bug de sistema durante la verificación, se caza y arregla en el momento (regla "sin cabos sueltos"), no se difiere.
