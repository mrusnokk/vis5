using Rdg.Dal;

namespace Rdg.Bl;

public class OrderConfirmation : OrderDocument
{
    private readonly ObjednavkaRow objednavka;

    public OrderConfirmation(ObjednavkaRow objednavka)
    {
        this.objednavka = objednavka ?? throw new ArgumentNullException(nameof(objednavka));
    }

    public override string TypDokumentu => "Potvrzení objednávky";

    public override string ZiskejObsah()
    {
        return $"Potvrzeni objednavky c. {objednavka.Number}, Zakaznik: {objednavka.Zakaznik.Jmeno}";
    }
}
