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
