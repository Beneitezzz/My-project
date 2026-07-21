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

        switch (ExpansionLogica.Evaluar(abierta, dinero, precio))
        {
            case ResultadoExpansion.TiendaAbierta:
                Debug.Log("No podés expandirte con la tienda abierta. Cerrá primero.");
                return;
            case ResultadoExpansion.PlataInsuficiente:
                Debug.Log($"No te alcanza: necesitás ${precio} y tenés ${dinero}.");
                return;
        }

        if (ManejadorDinero.Instancia != null && ManejadorDinero.Instancia.Gastar(precio))
        {
            Debug.Log($"Local anexado por ${precio}. Al amanecer los clientes van a poder entrar.");
            gameObject.SetActive(false);
        }
    }
}
