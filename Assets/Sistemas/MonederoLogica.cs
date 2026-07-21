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
