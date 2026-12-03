using Rdg.Dal;

namespace Rdg.Bl;

public interface IPricingStrategy
{
    string Nazev { get; }
    Money SpoctiCenu(ObjednavkaRow objednavka);
}
