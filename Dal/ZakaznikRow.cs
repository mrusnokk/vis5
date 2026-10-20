using System.Text.Json.Serialization;

namespace Rdg.Dal;

public class ZakaznikRow : IRow
{
    public int Id { get; set; }
    public string Jmeno { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [JsonIgnore]
    public UnitOfWork? Uow { get; set; }

    private List<AdresaRow>? adresy;

    [JsonIgnore]
    public bool AdresyNactene => adresy is not null;

    [JsonIgnore]
    public List<AdresaRow> Adresy
    {
        get
        {
            adresy ??= AdresaRow.FindByZakaznik(
                Id,
                Uow ?? throw new InvalidOperationException("Zákazník není navázaný na Unit of Work."));

            return adresy;
        }
    }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Jmeno))
        {
            throw new ArgumentException("Jméno zákazníka je povinné.");
        }

        if (string.IsNullOrWhiteSpace(Email) || !Email.Contains('@'))
        {
            throw new ArgumentException("E-mail zákazníka není platný.");
        }
    }

    public void Insert()
    {
        Validate();

        Id = Uloziste.ProvedVloz(
            Uow,
            "INSERT INTO Zakaznici (Jmeno, Email) VALUES (@Jmeno, @Email); SELECT last_insert_rowid();",
            p =>
            {
                p.AddWithValue("@Jmeno", Jmeno);
                p.AddWithValue("@Email", Email);
            });
    }

    public void Update()
    {
        Validate();

        var radky = Uloziste.ProvedPocet(
            Uow,
            "UPDATE Zakaznici SET Jmeno = @Jmeno, Email = @Email WHERE Id = @Id;",
            p =>
            {
                p.AddWithValue("@Jmeno", Jmeno);
                p.AddWithValue("@Email", Email);
                p.AddWithValue("@Id", Id);
            });

        if (radky == 0)
        {
            throw new InvalidOperationException($"Zákazník {Id} neexistuje.");
        }
    }

    public void Delete()
    {
        Uloziste.Proved(
            Uow,
            "DELETE FROM Zakaznici WHERE Id = @Id;",
            p => p.AddWithValue("@Id", Id));
    }

    public static ZakaznikRow? Find(int id, UnitOfWork uow)
    {
        var zMapy = uow.Mapa.Get<ZakaznikRow>(id);

        if (zMapy is not null)
        {
            return zMapy;
        }

        Uloziste.Zakaznici.ZaznamenejCteni();

        var radek = Uloziste.DotazJeden(
            uow,
            "SELECT Id, Jmeno, Email FROM Zakaznici WHERE Id = @Id;",
            r => new ZakaznikRow
            {
                Id = r.GetInt32(0),
                Jmeno = r.GetString(1),
                Email = r.GetString(2)
            },
            p => p.AddWithValue("@Id", id));

        return radek is null ? null : uow.Nacteno(radek);
    }

    public static ZakaznikRow? FindByEmail(string email, UnitOfWork uow)
    {
        Uloziste.Zakaznici.ZaznamenejCteni();

        var radek = Uloziste.DotazJeden(
            uow,
            "SELECT Id, Jmeno, Email FROM Zakaznici WHERE LOWER(Email) = LOWER(@Email) LIMIT 1;",
            r => new ZakaznikRow
            {
                Id = r.GetInt32(0),
                Jmeno = r.GetString(1),
                Email = r.GetString(2)
            },
            p => p.AddWithValue("@Email", email));

        return radek is null ? null : uow.Nacteno(radek);
    }

    public static List<ZakaznikRow> FindAll(UnitOfWork uow)
    {
        Uloziste.Zakaznici.ZaznamenejCteni();

        var radky = Uloziste.DotazVsechny(
            uow,
            "SELECT Id, Jmeno, Email FROM Zakaznici;",
            r => new ZakaznikRow
            {
                Id = r.GetInt32(0),
                Jmeno = r.GetString(1),
                Email = r.GetString(2)
            });

        return radky.Select(x => uow.Nacteno(x)).ToList();
    }
}
