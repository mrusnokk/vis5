using System.Text.Json.Serialization;

namespace Rdg.Dal;

public class MaterialRow : IRow
{
    public int Id { get; set; }
    public string Nazev { get; set; } = string.Empty;

    [JsonIgnore]
    public UnitOfWork? Uow { get; set; }

    public void Insert()
    {
        Id = Uloziste.ProvedVloz(
            Uow,
            "INSERT INTO Materialy (Nazev) VALUES (@Nazev); SELECT last_insert_rowid();",
            p => p.AddWithValue("@Nazev", Nazev));
    }

    public void Update()
    {
        var radky = Uloziste.ProvedPocet(
            Uow,
            "UPDATE Materialy SET Nazev = @Nazev WHERE Id = @Id;",
            p =>
            {
                p.AddWithValue("@Nazev", Nazev);
                p.AddWithValue("@Id", Id);
            });

        if (radky == 0)
        {
            throw new InvalidOperationException($"Materiál {Id} neexistuje.");
        }
    }

    public void Delete()
    {
        Uloziste.Proved(
            Uow,
            "DELETE FROM Materialy WHERE Id = @Id;",
            p => p.AddWithValue("@Id", Id));
    }

    public static MaterialRow? Find(int id, UnitOfWork uow)
    {
        var zMapy = uow.Mapa.Get<MaterialRow>(id);

        if (zMapy is not null)
        {
            return zMapy;
        }

        Uloziste.Materialy.ZaznamenejCteni();

        var radek = Uloziste.DotazJeden(
            uow,
            "SELECT Id, Nazev FROM Materialy WHERE Id = @Id;",
            r => new MaterialRow
            {
                Id = r.GetInt32(0),
                Nazev = r.GetString(1)
            },
            p => p.AddWithValue("@Id", id));

        return radek is null ? null : uow.Nacteno(radek);
    }

    public static List<MaterialRow> FindAll(UnitOfWork uow)
    {
        Uloziste.Materialy.ZaznamenejCteni();

        var radky = Uloziste.DotazVsechny(
            uow,
            "SELECT Id, Nazev FROM Materialy;",
            r => new MaterialRow
            {
                Id = r.GetInt32(0),
                Nazev = r.GetString(1)
            });

        return radky.Select(x => uow.Nacteno(x)).ToList();
    }
}
