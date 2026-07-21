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
