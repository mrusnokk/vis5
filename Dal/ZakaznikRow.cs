using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;

namespace Rdg.Dal;

public abstract class ZakaznikRow : IRow
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string BillingAddress { get; set; } = string.Empty;

    public abstract string TypZakaznika { get; } // "P" = osoba, "C" = firma
    public abstract string Jmeno { get; }        // Zobrazované jméno / název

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

    public virtual void Validate()
    {
        if (string.IsNullOrWhiteSpace(Email) || !Email.Contains('@'))
        {
            throw new ArgumentException("E-mail zákazníka není platný.");
        }
    }

    public abstract void Insert();
    public abstract void Update();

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

        var sql = @"
            SELECT Id, TypZakaznika, Email, Phone, BillingAddress,
                   FirstName, LastName, BirthDate,
                   CompanyName, ICO, DIC, ContactPerson
            FROM Zakaznici
            WHERE Id = @Id;";

        var radek = Uloziste.DotazJeden(
            uow,
            sql,
            MapujZaznam,
            p => p.AddWithValue("@Id", id));

        return radek is null ? null : uow.Nacteno(radek);
    }

    public static ZakaznikRow? FindByEmail(string email, UnitOfWork uow)
    {
        Uloziste.Zakaznici.ZaznamenejCteni();

        var sql = @"
            SELECT Id, TypZakaznika, Email, Phone, BillingAddress,
                   FirstName, LastName, BirthDate,
                   CompanyName, ICO, DIC, ContactPerson
            FROM Zakaznici
            WHERE LOWER(Email) = LOWER(@Email)
            LIMIT 1;";

        var radek = Uloziste.DotazJeden(
            uow,
            sql,
            MapujZaznam,
            p => p.AddWithValue("@Email", email));

        return radek is null ? null : uow.Nacteno(radek);
    }

    public static List<ZakaznikRow> FindAll(UnitOfWork uow)
    {
        Uloziste.Zakaznici.ZaznamenejCteni();

        var sql = @"
            SELECT Id, TypZakaznika, Email, Phone, BillingAddress,
                   FirstName, LastName, BirthDate,
                   CompanyName, ICO, DIC, ContactPerson
            FROM Zakaznici;";

        var radky = Uloziste.DotazVsechny(
            uow,
            sql,
            MapujZaznam);

        return radky.Select(x => uow.Nacteno(x)).ToList();
    }

    public static ZakaznikRow MapujZaznam(SqliteDataReader r)
    {
        var id = r.GetInt32(0);
        var typ = r.IsDBNull(1) ? "P" : r.GetString(1);
        var email = r.GetString(2);
        var phone = r.IsDBNull(3) ? string.Empty : r.GetString(3);
        var billingAddress = r.IsDBNull(4) ? string.Empty : r.GetString(4);

        if (typ == "C")
        {
            var companyName = r.IsDBNull(8) ? string.Empty : r.GetString(8);
            var ico = r.IsDBNull(9) ? string.Empty : r.GetString(9);
            var dic = r.IsDBNull(10) ? string.Empty : r.GetString(10);
            var contactPerson = r.IsDBNull(11) ? string.Empty : r.GetString(11);

            return new CompanyCustomerRow
            {
                Id = id,
                Email = email,
                Phone = phone,
                BillingAddress = billingAddress,
                CompanyName = companyName,
                ICO = ico,
                DIC = dic,
                ContactPerson = contactPerson
            };
        }
        else
        {
            var firstName = r.IsDBNull(5) ? string.Empty : r.GetString(5);
            var lastName = r.IsDBNull(6) ? string.Empty : r.GetString(6);
            DateTime? birthDate = null;
            if (!r.IsDBNull(7))
            {
                if (DateTime.TryParse(r.GetString(7), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
                {
                    birthDate = dt;
                }
            }

            return new PersonCustomerRow
            {
                Id = id,
                Email = email,
                Phone = phone,
                BillingAddress = billingAddress,
                FirstName = firstName,
                LastName = lastName,
                BirthDate = birthDate
            };
        }
    }
}
