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
