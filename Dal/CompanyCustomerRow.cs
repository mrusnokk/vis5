namespace Rdg.Dal;

public class CompanyCustomerRow : ZakaznikRow
{
    public string CompanyName { get; set; } = string.Empty;
    public string ICO { get; set; } = string.Empty;
    public string DIC { get; set; } = string.Empty;
    public string ContactPerson { get; set; } = string.Empty;

    public override string TypZakaznika => "C";

    public override string Jmeno => CompanyName;

    public override void Validate()
    {
        base.Validate();

        if (string.IsNullOrWhiteSpace(CompanyName))
        {
            throw new ArgumentException("Název firmy (CompanyName) je povinný.");
        }

        if (string.IsNullOrWhiteSpace(ICO) || ICO.Trim().Length < 6)
        {
            throw new ArgumentException("IČO firmy je povinné a musí mít platný formát.");
        }
    }

    public override void Insert()
    {
        Validate();

        var sql = @"
            INSERT INTO Zakaznici 
                (TypZakaznika, Email, Phone, BillingAddress, CompanyName, ICO, DIC, ContactPerson)
            VALUES 
                ('C', @Email, @Phone, @BillingAddress, @CompanyName, @ICO, @DIC, @ContactPerson);
            SELECT last_insert_rowid();";

        Id = Uloziste.ProvedVloz(
            Uow,
            sql,
            p =>
            {
                p.AddWithValue("@Email", Email);
                p.AddWithValue("@Phone", Phone ?? string.Empty);
                p.AddWithValue("@BillingAddress", BillingAddress ?? string.Empty);
                p.AddWithValue("@CompanyName", CompanyName);
                p.AddWithValue("@ICO", ICO);
                p.AddWithValue("@DIC", DIC ?? string.Empty);
                p.AddWithValue("@ContactPerson", ContactPerson ?? string.Empty);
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
                CompanyName = @CompanyName,
                ICO = @ICO,
                DIC = @DIC,
                ContactPerson = @ContactPerson
            WHERE Id = @Id AND TypZakaznika = 'C';";

        var radky = Uloziste.ProvedPocet(
            Uow,
            sql,
            p =>
            {
                p.AddWithValue("@Email", Email);
                p.AddWithValue("@Phone", Phone ?? string.Empty);
                p.AddWithValue("@BillingAddress", BillingAddress ?? string.Empty);
                p.AddWithValue("@CompanyName", CompanyName);
                p.AddWithValue("@ICO", ICO);
                p.AddWithValue("@DIC", DIC ?? string.Empty);
                p.AddWithValue("@ContactPerson", ContactPerson ?? string.Empty);
                p.AddWithValue("@Id", Id);
            });

        if (radky == 0)
        {
            throw new InvalidOperationException($"Zákazník (firma) {Id} neexistuje.");
        }
    }

    public static new CompanyCustomerRow? Find(int id, UnitOfWork uow)
    {
        var zakaznik = ZakaznikRow.Find(id, uow);
        return zakaznik as CompanyCustomerRow;
    }

    public static new List<CompanyCustomerRow> FindAll(UnitOfWork uow)
    {
        return ZakaznikRow.FindAll(uow).OfType<CompanyCustomerRow>().ToList();
    }
}
