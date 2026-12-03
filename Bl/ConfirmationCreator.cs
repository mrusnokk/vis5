using Rdg.Dal;

namespace Rdg.Bl;

public class ConfirmationCreator : DocumentCreator
{
    public override OrderDocument CreateDocument(ObjednavkaRow objednavka)
    {
        return new OrderConfirmation(objednavka);
    }
}
