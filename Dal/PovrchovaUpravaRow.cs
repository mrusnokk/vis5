using System.Text.Json.Serialization;
using Rdg.Bl;

namespace Rdg.Dal;

public class PovrchovaUpravaRow : BaseEntity, IRow
{
    public string Nazev { get; set; } = string.Empty;

    [JsonIgnore]
    public UnitOfWork? Uow { get; set; }

    public void Insert()
    {
        Id = Uloziste.ProvedVloz(
            Uow,
            "INSERT INTO PovrchoveUpravy (Nazev) VALUES (@Nazev); SELECT last_insert_rowid();",
            p => p.AddWithValue("@Nazev", Nazev));
    }

    public void Update()
    {
        MarkUpdated();
        var radky = Uloziste.ProvedPocet(
            Uow,
            "UPDATE PovrchoveUpravy SET Nazev = @Nazev WHERE Id = @Id;",
            p =>
            {
                p.AddWithValue("@Nazev", Nazev);
                p.AddWithValue("@Id", Id);
            });

        if (radky == 0)
        {
            throw new InvalidOperationException($"Povrchová úprava {Id} neexistuje.");
        }
    }

    public void Delete()
    {
        Uloziste.Proved(
            Uow,
            "DELETE FROM PovrchoveUpravy WHERE Id = @Id;",
            p => p.AddWithValue("@Id", Id));
    }

    public static PovrchovaUpravaRow? Find(int id, UnitOfWork uow)
    {
        var zMapy = uow.Mapa.Get<PovrchovaUpravaRow>(id);

        if (zMapy is not null)
        {
            return zMapy;
        }

        Uloziste.PovrchoveUpravy.ZaznamenejCteni();

        var radek = Uloziste.DotazJeden(
            uow,
            "SELECT Id, Nazev FROM PovrchoveUpravy WHERE Id = @Id;",
            r => new PovrchovaUpravaRow
            {
                Id = r.GetInt32(0),
                Nazev = r.GetString(1)
            },
            p => p.AddWithValue("@Id", id));

        return radek is null ? null : uow.Nacteno(radek);
    }

    public static PovrchovaUpravaRow? FindByNazev(string nazev, UnitOfWork uow)
    {
        Uloziste.PovrchoveUpravy.ZaznamenejCteni();

        var radek = Uloziste.DotazJeden(
            uow,
            "SELECT Id, Nazev FROM PovrchoveUpravy WHERE LOWER(Nazev) = LOWER(@Nazev) LIMIT 1;",
            r => new PovrchovaUpravaRow
            {
                Id = r.GetInt32(0),
                Nazev = r.GetString(1)
            },
            p => p.AddWithValue("@Nazev", nazev));

        return radek is null ? null : uow.Nacteno(radek);
    }

    public static List<PovrchovaUpravaRow> FindAll(UnitOfWork uow)
    {
        Uloziste.PovrchoveUpravy.ZaznamenejCteni();

        var radky = Uloziste.DotazVsechny(
            uow,
            "SELECT Id, Nazev FROM PovrchoveUpravy;",
            r => new PovrchovaUpravaRow
            {
                Id = r.GetInt32(0),
                Nazev = r.GetString(1)
            });

        return radky.Select(x => uow.Nacteno(x)).ToList();
    }
}
