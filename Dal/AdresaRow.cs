using System.Text.Json.Serialization;
using Rdg.Bl;

namespace Rdg.Dal;

public class AdresaRow : BaseEntity, IRow
{
    public int ZakaznikId { get; set; }
    public string Ulice { get; set; } = string.Empty;
    public string Mesto { get; set; } = string.Empty;
    public string Psc { get; set; } = string.Empty;

    [JsonIgnore]
    public UnitOfWork? Uow { get; set; }

    [JsonIgnore]
    public ZakaznikRow? Zakaznik { get; set; }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Ulice) || string.IsNullOrWhiteSpace(Mesto) || string.IsNullOrWhiteSpace(Psc))
        {
            throw new ArgumentException("Adresa (ulice, město, PSČ) je povinná.");
        }
    }

    public void Insert()
    {
        if (Zakaznik is not null)
        {
            ZakaznikId = Zakaznik.Id;
        }

        Validate();

        Id = Uloziste.ProvedVloz(
            Uow,
            "INSERT INTO Adresy (ZakaznikId, Ulice, Mesto, Psc) VALUES (@ZakaznikId, @Ulice, @Mesto, @Psc); SELECT last_insert_rowid();",
            p =>
            {
                p.AddWithValue("@ZakaznikId", ZakaznikId);
                p.AddWithValue("@Ulice", Ulice);
                p.AddWithValue("@Mesto", Mesto);
                p.AddWithValue("@Psc", Psc);
            });
    }

    public void Update()
    {
        Validate();
        MarkUpdated();

        var radky = Uloziste.ProvedPocet(
            Uow,
            "UPDATE Adresy SET ZakaznikId = @ZakaznikId, Ulice = @Ulice, Mesto = @Mesto, Psc = @Psc WHERE Id = @Id;",
            p =>
            {
                p.AddWithValue("@ZakaznikId", ZakaznikId);
                p.AddWithValue("@Ulice", Ulice);
                p.AddWithValue("@Mesto", Mesto);
                p.AddWithValue("@Psc", Psc);
                p.AddWithValue("@Id", Id);
            });

        if (radky == 0)
        {
            throw new InvalidOperationException($"Adresa {Id} neexistuje.");
        }
    }

    public void Delete()
    {
        Uloziste.Proved(
            Uow,
            "DELETE FROM Adresy WHERE Id = @Id;",
            p => p.AddWithValue("@Id", Id));
    }

    public static AdresaRow? Find(int id, UnitOfWork uow)
    {
        var zMapy = uow.Mapa.Get<AdresaRow>(id);

        if (zMapy is not null)
        {
            return zMapy;
        }

        Uloziste.Adresy.ZaznamenejCteni();

        var radek = Uloziste.DotazJeden(
            uow,
            "SELECT Id, ZakaznikId, Ulice, Mesto, Psc FROM Adresy WHERE Id = @Id;",
            r => new AdresaRow
            {
                Id = r.GetInt32(0),
                ZakaznikId = r.GetInt32(1),
                Ulice = r.GetString(2),
                Mesto = r.GetString(3),
                Psc = r.GetString(4)
            },
            p => p.AddWithValue("@Id", id));

        return radek is null ? null : uow.Nacteno(radek);
    }

    public static List<AdresaRow> FindByZakaznik(int zakaznikId, UnitOfWork uow)
    {
        Uloziste.Adresy.ZaznamenejCteni();

        var radky = Uloziste.DotazVsechny(
            uow,
            "SELECT Id, ZakaznikId, Ulice, Mesto, Psc FROM Adresy WHERE ZakaznikId = @ZakaznikId;",
            r => new AdresaRow
            {
                Id = r.GetInt32(0),
                ZakaznikId = r.GetInt32(1),
                Ulice = r.GetString(2),
                Mesto = r.GetString(3),
                Psc = r.GetString(4)
            },
            p => p.AddWithValue("@ZakaznikId", zakaznikId));

        return radky.Select(x => uow.Nacteno(x)).ToList();
    }
}
