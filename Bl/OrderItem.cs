namespace Rdg.Bl;

public class OrderItem : BaseEntity
{
    public string Nazev { get; set; } = string.Empty;

    public Money JednotkovaCena { get; private set; }

    public int PocetKusu { get; set; }

    public Money CelkovaCena => JednotkovaCena * PocetKusu;

    public OrderItem(string nazev, Money jednotkovaCena, int pocetKusu = 1)
    {
        if (string.IsNullOrWhiteSpace(nazev))
        {
            throw new ArgumentException("Název položky nesmí být prázdný.", nameof(nazev));
        }

        if (pocetKusu <= 0)
        {
            throw new ArgumentException("Počet kusů musí být větší než nula.", nameof(pocetKusu));
        }

        Nazev = nazev;
        JednotkovaCena = jednotkovaCena ?? throw new ArgumentNullException(nameof(jednotkovaCena));
        PocetKusu = pocetKusu;
    }
    public void NastavCenu(Money novaCena)
    {
        JednotkovaCena = novaCena ?? throw new ArgumentNullException(nameof(novaCena));
        MarkUpdated();
    }
}
