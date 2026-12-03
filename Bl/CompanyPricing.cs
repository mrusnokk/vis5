using Rdg.Dal;

namespace Rdg.Bl;

public class CompanyPricing : IPricingStrategy
{
    public string Nazev => "Firemní cena (-10 %)";

    public Money SpoctiCenu(ObjednavkaRow objednavka)
    {
        if (objednavka is null)
        {
            throw new ArgumentNullException(nameof(objednavka));
        }

        var cenaPolozek = objednavka.SpoctiCenuPolozek();
        return cenaPolozek * 0.90m;
    }
}
