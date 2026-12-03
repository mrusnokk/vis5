using Rdg.Dal;

namespace Rdg.Bl;

public class DeliveryNoteCreator : DocumentCreator
{
    public override OrderDocument CreateDocument(ObjednavkaRow objednavka)
    {
        return new DeliveryNote(objednavka);
    }
}
