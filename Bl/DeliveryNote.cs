using Rdg.Dal;

namespace Rdg.Bl;

public class DeliveryNote : OrderDocument
{
    private readonly ObjednavkaRow objednavka;

    public DeliveryNote(ObjednavkaRow objednavka)
    {
        this.objednavka = objednavka ?? throw new ArgumentNullException(nameof(objednavka));
    }

    public override string TypDokumentu => "Dodací list";

    public override string ZiskejObsah()
    {
        var polozkyText = objednavka.Polozky.Count > 0
            ? string.Join(", ", objednavka.Polozky.Select(p => $"{p.Nazev} ({p.PocetKusu} ks)"))
            : "Zadne polozky";

        return $"Dodaci list k objednavce c. {objednavka.Number}, Polozky: {polozkyText}";
    }
}
