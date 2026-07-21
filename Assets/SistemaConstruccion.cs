using UnityEngine;
using UnityEngine.InputSystem;

public class SistemaConstruccion : MonoBehaviour
{
    [Header("Configuración")]
    public Camera camaraJugador;
    public LayerMask capaSuelo;
    public float distanciaMaxima = 10f;
    public float velocidadRotacion = 20f;
    public Material materialFantasma;

    private GameObject objetoFantasma;
    private bool estaConstruyendo = false;
    private Material[] materialesOriginales;
    private Collider[] collidersFantasma;
    private MejoraData datosActuales;

    void Update()
    {
        if (!estaConstruyendo || objetoFantasma == null) return;

        Ray rayo = camaraJugador.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));

        if (Physics.Raycast(rayo, out RaycastHit choque, distanciaMaxima, capaSuelo))
        {
            objetoFantasma.transform.position = choque.point;

            float rot = Mouse.current.scroll.ReadValue().y * velocidadRotacion;
            objetoFantasma.transform.Rotate(Vector3.up, rot);

            if (Mouse.current.leftButton.wasPressedThisFrame)
                ConfirmarColocacion();
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
            CancelarConstruccion();
    }

    public void IniciarConstruccion(MejoraData datos)
    {
        datosActuales = datos;
        objetoFantasma = Instantiate(datos.prefabMejora);

        MonoBehaviour[] scripts = objetoFantasma.GetComponentsInChildren<MonoBehaviour>();
        foreach (var s in scripts) s.enabled = false;

        // El fantasma no tiene que chocar con el jugador mientras se posiciona.
        // Los colliders se reactivan al confirmar la colocación.
        collidersFantasma = objetoFantasma.GetComponentsInChildren<Collider>();
        foreach (var c in collidersFantasma) c.enabled = false;

        if (objetoFantasma.GetComponent<Rigidbody>() != null)
            objetoFantasma.GetComponent<Rigidbody>().isKinematic = true;

        AplicarMaterialFantasma();
        estaConstruyendo = true;
    }

    void ConfirmarColocacion()
    {
        // Se cobra recién acá, no al comprar: así cancelar la construcción no cuesta plata.
        bool cobrado = datosActuales != null
                       && ManejadorDinero.Instancia != null
                       && ManejadorDinero.Instancia.Gastar(datosActuales.precio);

        if (!cobrado)
        {
            Debug.LogWarning("No se pudo cobrar la mejora al colocarla. Se cancela la colocación.");
            CancelarConstruccion();
            return;
        }

        RestaurarMateriales();

        MonoBehaviour[] scripts = objetoFantasma.GetComponentsInChildren<MonoBehaviour>();
        foreach (var s in scripts) s.enabled = true;

        if (collidersFantasma != null)
        {
            foreach (var c in collidersFantasma)
                if (c != null) c.enabled = true;
        }

        if (objetoFantasma.GetComponent<Rigidbody>() != null)
            objetoFantasma.GetComponent<Rigidbody>().isKinematic = false;

        GameObject contenedor = GameObject.Find("__MUEBLES_INSTALADOS__");
        if (contenedor != null) objetoFantasma.transform.SetParent(contenedor.transform);

        objetoFantasma = null;
        collidersFantasma = null;
        datosActuales = null;
        estaConstruyendo = false;
        Debug.Log("Objeto instalado correctamente.");
    }

    void CancelarConstruccion()
    {
        Destroy(objetoFantasma);
        objetoFantasma = null;
        collidersFantasma = null;
        materialesOriginales = null;
        datosActuales = null;
        estaConstruyendo = false;
    }

    void AplicarMaterialFantasma()
    {
        if (materialFantasma == null) return;

        Renderer[] renderers = objetoFantasma.GetComponentsInChildren<Renderer>();
        materialesOriginales = new Material[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            materialesOriginales[i] = renderers[i].material;
            renderers[i].material = materialFantasma;
        }
    }

    void RestaurarMateriales()
    {
        if (materialFantasma == null || materialesOriginales == null) return;

        Renderer[] renderers = objetoFantasma.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length && i < materialesOriginales.Length; i++)
            renderers[i].material = materialesOriginales[i];

        materialesOriginales = null;
    }
}
