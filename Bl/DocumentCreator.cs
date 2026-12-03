using Rdg.Dal;

namespace Rdg.Bl;

public abstract class DocumentCreator
{
    public abstract OrderDocument CreateDocument(ObjednavkaRow objednavka);

    public string VytiskniDokument(ObjednavkaRow objednavka)
    {
        var dokument = CreateDocument(objednavka);
        return dokument.ZiskejObsah();
    }
}
