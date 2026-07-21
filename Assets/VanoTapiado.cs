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
