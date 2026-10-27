using System.Text.Json.Serialization;

namespace Rdg.Dal;

public class MaterialRow : IRow
{
    public int Id { get; set; }
    public string Nazev { get; set; } = string.Empty;

    [JsonIgnore]
    public UnitOfWork? Uow { get; set; }

    private List<PovrchovaUpravaRow>? upravy;

    [JsonIgnore]
    public bool UpravyNactene => upravy is not null;

    [JsonIgnore]
    public List<PovrchovaUpravaRow> Upravy
    {
        get
        {
            upravy ??= NactiUpravy();
            return upravy;
        }
    }

    public List<PovrchovaUpravaRow> NactiUpravy()
    {
        Uloziste.PovrchoveUpravy.ZaznamenejCteni();

        var sql = @"
            SELECT p.Id, p.Nazev
            FROM PovrchoveUpravy p
            INNER JOIN MaterialPovrchy mp ON mp.PovrchovaUpravaId = p.Id
            WHERE mp.MaterialId = @MaterialId;";

        var radky = Uloziste.DotazVsechny(
            Uow,
            sql,
            r => new PovrchovaUpravaRow
            {
                Id = r.GetInt32(0),
                Nazev = r.GetString(1)
            },
            p => p.AddWithValue("@MaterialId", Id));

        return radky.Select(x => Uow is not null ? Uow.Nacteno(x) : x).ToList();
    }

    public void PridejUpravu(PovrchovaUpravaRow uprava)
    {
        //vlozi jen pokud neni duplicita
        var sql = @"
            INSERT OR IGNORE INTO MaterialPovrchy (MaterialId, PovrchovaUpravaId)
            VALUES (@MaterialId, @PovrchovaUpravaId);";

        Uloziste.Proved(
            Uow,
            sql,
            p =>
            {
                p.AddWithValue("@MaterialId", Id);
                p.AddWithValue("@PovrchovaUpravaId", uprava.Id);
            });

        upravy = null;
    }

    public void OdeberUpravu(PovrchovaUpravaRow uprava)
    {
        OdeberUpravu(uprava.Id);
    }

    public void OdeberUpravu(int upravaId)
    {
        var sql = "DELETE FROM MaterialPovrchy WHERE MaterialId = @MaterialId AND PovrchovaUpravaId = @PovrchovaUpravaId;";

        Uloziste.Proved(
            Uow,
            sql,
            p =>
            {
                p.AddWithValue("@MaterialId", Id);
                p.AddWithValue("@PovrchovaUpravaId", upravaId);
            });

        upravy = null; // invalidace cache
    }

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
