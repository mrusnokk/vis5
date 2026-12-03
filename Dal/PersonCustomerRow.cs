using System.Globalization;

namespace Rdg.Dal;

public class PersonCustomerRow : ZakaznikRow
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime? BirthDate { get; set; }

    public override string TypZakaznika => "P";

    public override string Jmeno => string.IsNullOrWhiteSpace(LastName) ? FirstName : $"{FirstName} {LastName}".Trim();

    public override void Validate()
    {
        base.Validate();

        if (string.IsNullOrWhiteSpace(FirstName))
        {
            throw new ArgumentException("Jméno (FirstName) fyzické osoby je povinné.");
        }

        if (string.IsNullOrWhiteSpace(LastName))
        {
            throw new ArgumentException("Příjmení (LastName) fyzické osoby je povinné.");
        }
    }

    public override void Insert()
    {
        Validate();

        var sql = @"
            INSERT INTO Zakaznici 
                (TypZakaznika, Email, Phone, BillingAddress, FirstName, LastName, BirthDate)
            VALUES 
                ('P', @Email, @Phone, @BillingAddress, @FirstName, @LastName, @BirthDate);
            SELECT last_insert_rowid();";

        Id = Uloziste.ProvedVloz(
            Uow,
            sql,
            p =>
            {
                p.AddWithValue("@Email", Email);
                p.AddWithValue("@Phone", Phone ?? string.Empty);
                p.AddWithValue("@BillingAddress", BillingAddress ?? string.Empty);
                p.AddWithValue("@FirstName", FirstName);
                p.AddWithValue("@LastName", LastName);
                p.AddWithValue("@BirthDate", BirthDate.HasValue 
                    ? BirthDate.Value.ToString("o", CultureInfo.InvariantCulture) 
                    : (object)DBNull.Value);
            });
    }

    public override void Update()
    {
        Validate();
        MarkUpdated();

        var sql = @"
            UPDATE Zakaznici
            SET Email = @Email,
                Phone = @Phone,
                BillingAddress = @BillingAddress,
                FirstName = @FirstName,
                LastName = @LastName,
                BirthDate = @BirthDate
            WHERE Id = @Id AND TypZakaznika = 'P';";

        var radky = Uloziste.ProvedPocet(
            Uow,
            sql,
            p =>
            {
                p.AddWithValue("@Email", Email);
                p.AddWithValue("@Phone", Phone ?? string.Empty);
                p.AddWithValue("@BillingAddress", BillingAddress ?? string.Empty);
                p.AddWithValue("@FirstName", FirstName);
                p.AddWithValue("@LastName", LastName);
                p.AddWithValue("@BirthDate", BirthDate.HasValue 
                    ? BirthDate.Value.ToString("o", CultureInfo.InvariantCulture) 
                    : (object)DBNull.Value);
                p.AddWithValue("@Id", Id);
            });

        if (radky == 0)
        {
            throw new InvalidOperationException($"Zákazník (osoba) {Id} neexistuje.");
        }
    }

    public static new PersonCustomerRow? Find(int id, UnitOfWork uow)
    {
        var zakaznik = ZakaznikRow.Find(id, uow);
        return zakaznik as PersonCustomerRow;
    }

    public static new List<PersonCustomerRow> FindAll(UnitOfWork uow)
    {
        return ZakaznikRow.FindAll(uow).OfType<PersonCustomerRow>().ToList();
    }
}
