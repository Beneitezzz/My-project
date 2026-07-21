using UnityEngine;

public class TiendaVirtual : MonoBehaviour
{
    [Header("Referencias de Scripts")]
    public ManejadorDinero economia;
    public SistemaConstruccion constructor; // Arrastrá aquí el objeto con el script de construcción

    [Header("UI")]
    public GameObject panelPC; // Para cerrar el menú al comprar

    public void ComprarMejora(MejoraData datos)
    {
        if (ManejadorCartel.Instancia != null && ManejadorCartel.Instancia.tiendaAbierta)
        {
            Debug.Log("No podés remodelar con la tienda abierta. Cerrá la tienda primero.");
            return;
        }

        Debug.Log("Intentando comprar: " + datos.nombreMejora); // <--- DEBUG 1

        // Acá solo se CHEQUEA que alcance. El cobro real lo hace SistemaConstruccion al
        // confirmar la colocación, así cancelar la construcción no te cuesta plata.
        if (MonederoLogica.PuedeGastar(economia.dineroActual, datos.precio))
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
    }
}