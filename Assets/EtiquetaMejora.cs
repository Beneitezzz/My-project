using UnityEngine;
using TMPro;

// Escribe la etiqueta del botón de compra leyendo el MejoraData, para que el precio que se
// muestra no pueda quedar desincronizado del que realmente se cobra (el bug del cartel que
// decía $200 mientras se descontaban $100).
// Se refresca cada vez que el panel se abre, así también acompaña un cambio de precio en runtime.
public class EtiquetaMejora : MonoBehaviour
{
    [Tooltip("La mejora cuyo nombre y precio se muestran en este botón")]
    public MejoraData datos;

    [Tooltip("El texto del botón. Si se deja vacío, se busca solo entre los hijos.")]
    public TMP_Text etiqueta;

    void OnEnable()
    {
        if (etiqueta == null) etiqueta = GetComponentInChildren<TMP_Text>();
        Refrescar();
    }

    public void Refrescar()
    {
        if (datos == null || etiqueta == null) return;

        // "0.##" evita mostrar "$100.00" cuando el precio es redondo, pero conserva
        // los decimales si alguna vez ponés un precio como 99.5.
        etiqueta.text = $"Comprar {datos.nombreMejora} - ${datos.precio.ToString("0.##")}";
    }
}
