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

    [Test]
    public void Evaluar_TiendaAbiertaYSinPlata_PriorizaTiendaAbierta()
    {
        // Las dos condiciones en contra a la vez: el motivo reportado tiene que ser la tienda
        // abierta. El orden de los chequeos es parte de la regla — define qué mensaje ve el jugador.
        Assert.AreEqual(ResultadoExpansion.TiendaAbierta, ExpansionLogica.Evaluar(true, 50f, 100f));
    }
}
