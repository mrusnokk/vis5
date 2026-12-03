using Rdg.Dal;

namespace Rdg.Bl;

public class StandardPricing : IPricingStrategy
{
    public string Nazev => "Standardní cena";

    public Money SpoctiCenu(ObjednavkaRow objednavka)
    {
        if (objednavka is null)
        {
            throw new ArgumentNullException(nameof(objednavka));
        }

        return objednavka.SpoctiCenuPolozek();
    }
}
