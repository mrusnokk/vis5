using System.Globalization;
using System.Text.Json.Serialization;
using Rdg.Bl;

namespace Rdg.Dal;

public class ObjednavkaRow : BaseEntity, IRow
{
    public int Number { get; set; }
    public int ZakaznikId { get; set; }
    public int MaterialId { get; set; }
    public int Sirka { get; set; }
    public int Vyska { get; set; }
    public int Hloubka { get; set; }
    public string Poznamka { get; set; } = string.Empty;
    public string Stav { get; set; } = string.Empty;
    public DateTime VytvorenoAt
    {
        get => CreatedAt;
        set => CreatedAt = value;
    }

    [JsonIgnore]
    public List<OrderItem> Polozky { get; } = new();

    private DiscountPolicy? sleva;

    [JsonIgnore]
    public DiscountPolicy Sleva
    {
        get => sleva ??= new NoDiscount();
        set => sleva = value ?? new NoDiscount();
    }

    public void PridejPolozku(OrderItem polozka)
    {
        if (polozka is null) throw new ArgumentNullException(nameof(polozka));
        Polozky.Add(polozka);
        MarkUpdated();
    }

    public Money SpoctiCenuPolozek()
    {
        var celkem = Money.Zero();
        foreach (var polozka in Polozky)
        {
            celkem += polozka.CelkovaCena;
        }
        return celkem;
    }

    public Money SpoctiCenuPoSleve()
    {
        var mezisoucet = SpoctiCenuPolozek();
        return Sleva.ApplyDiscount(mezisoucet);
    }

    public void ZmenUdaje(int sirka, int vyska, int hloubka, string? poznamka = null)
    {
        Sirka = sirka;
        Vyska = vyska;
        Hloubka = hloubka;
        if (poznamka is not null)
        {
            Poznamka = poznamka;
        }
        MarkUpdated();
    }

    [JsonIgnore]
    public UnitOfWork? Uow { get; set; }
    private ZakaznikRow? zakaznik;
    private MaterialRow? material;

    [JsonIgnore]
    public bool ZakaznikNacten => zakaznik is not null;

    [JsonIgnore]
    public bool MaterialNacten => material is not null;

    [JsonIgnore]
    public ZakaznikRow Zakaznik
    {
        get
        {
            zakaznik ??= ZakaznikRow.Find(
                              ZakaznikId,
                              Uow ?? throw new InvalidOperationException("Objednávka není navázaná na Unit of Work."))
                          ?? throw new InvalidOperationException($"Zákazník {ZakaznikId} neexistuje.");

            return zakaznik;
        }
        set
        {
            zakaznik = value;
            ZakaznikId = value.Id;
        }
    }

    [JsonIgnore]
    public MaterialRow Material
    {
        get
        {
            material ??= MaterialRow.Find(
                              MaterialId,
                              Uow ?? throw new InvalidOperationException("Objednávka není navázaná na Unit of Work."))
                          ?? throw new InvalidOperationException($"Materiál {MaterialId} neexistuje.");

            return material;
        }
        set
        {
            material = value;
            MaterialId = value.Id;
        }
    }

    public void Validate(UnitOfWork uow)
    {
        if (Sirka <= 0 || Vyska <= 0 || Hloubka <= 0)
        {
            throw new ArgumentException("Rozměry musí být větší než 0.");
        }

        if (MaterialRow.Find(MaterialId, uow) is null)
        {
            throw new ArgumentException($"Materiál s ID {MaterialId} neexistuje.");
        }
    }

    public void Insert()
    {
        if (zakaznik is not null)
        {
            ZakaznikId = zakaznik.Id;
        }

        if (material is not null)
        {
            MaterialId = material.Id;
        }

        Validate(Uow ?? throw new InvalidOperationException("Objednávka není zaregistrovaná v Unit of Work."));

        Id = Uloziste.ProvedVloz(
            Uow,
            @"INSERT INTO Objednavky (ZakaznikId, MaterialId, Sirka, Vyska, Hloubka, Poznamka, Stav, VytvorenoAt)
              VALUES (@ZakaznikId, @MaterialId, @Sirka, @Vyska, @Hloubka, @Poznamka, @Stav, @VytvorenoAt);
              SELECT last_insert_rowid();",
            p =>
            {
                p.AddWithValue("@ZakaznikId", ZakaznikId);
                p.AddWithValue("@MaterialId", MaterialId);
                p.AddWithValue("@Sirka", Sirka);
                p.AddWithValue("@Vyska", Vyska);
                p.AddWithValue("@Hloubka", Hloubka);
                p.AddWithValue("@Poznamka", Poznamka ?? string.Empty);
                p.AddWithValue("@Stav", Stav ?? string.Empty);
                p.AddWithValue("@VytvorenoAt", VytvorenoAt.ToString("o", CultureInfo.InvariantCulture));
            });
    }

    public void Update()
    {
        Validate(Uow ?? throw new InvalidOperationException("Objednávka není zaregistrovaná v Unit of Work."));
        MarkUpdated();

        var radky = Uloziste.ProvedPocet(
            Uow,
            @"UPDATE Objednavky
              SET ZakaznikId = @ZakaznikId, MaterialId = @MaterialId, Sirka = @Sirka,
                  Vyska = @Vyska, Hloubka = @Hloubka, Poznamka = @Poznamka,
                  Stav = @Stav, VytvorenoAt = @VytvorenoAt
              WHERE Id = @Id;",
            p =>
            {
                p.AddWithValue("@ZakaznikId", ZakaznikId);
                p.AddWithValue("@MaterialId", MaterialId);
                p.AddWithValue("@Sirka", Sirka);
                p.AddWithValue("@Vyska", Vyska);
                p.AddWithValue("@Hloubka", Hloubka);
                p.AddWithValue("@Poznamka", Poznamka ?? string.Empty);
                p.AddWithValue("@Stav", Stav ?? string.Empty);
                p.AddWithValue("@VytvorenoAt", VytvorenoAt.ToString("o", CultureInfo.InvariantCulture));
                p.AddWithValue("@Id", Id);
            });

        if (radky == 0)
        {
            throw new InvalidOperationException($"Objednávka {Id} neexistuje.");
        }
    }

    public void Delete()
    {
        Uloziste.Proved(
            Uow,
            "DELETE FROM Objednavky WHERE Id = @Id;",
            p => p.AddWithValue("@Id", Id));
    }

    public static ObjednavkaRow? Find(int id, UnitOfWork uow)
    {
        var zMapy = uow.Mapa.Get<ObjednavkaRow>(id);

        if (zMapy is not null)
        {
            return zMapy;
        }

        Uloziste.Objednavky.ZaznamenejCteni();

        var radek = Uloziste.DotazJeden(
            uow,
            @"SELECT Id, ZakaznikId, MaterialId, Sirka, Vyska, Hloubka, Poznamka, Stav, VytvorenoAt
              FROM Objednavky WHERE Id = @Id;",
            Mapuj,
            p => p.AddWithValue("@Id", id));

        return radek is null ? null : uow.Nacteno(radek);
    }

    public static List<ObjednavkaRow> FindAll(UnitOfWork uow)
    {
        Uloziste.Objednavky.ZaznamenejCteni();

        var radky = Uloziste.DotazVsechny(
            uow,
            @"SELECT Id, ZakaznikId, MaterialId, Sirka, Vyska, Hloubka, Poznamka, Stav, VytvorenoAt
              FROM Objednavky;",
            Mapuj);

        return radky.Select(x => uow.Nacteno(x)).ToList();
    }

    private static ObjednavkaRow Mapuj(Microsoft.Data.Sqlite.SqliteDataReader r)
    {
        return new ObjednavkaRow
        {
            Id = r.GetInt32(0),
            ZakaznikId = r.GetInt32(1),
            MaterialId = r.GetInt32(2),
            Sirka = r.GetInt32(3),
            Vyska = r.GetInt32(4),
            Hloubka = r.GetInt32(5),
            Poznamka = r.IsDBNull(6) ? string.Empty : r.GetString(6),
            Stav = r.IsDBNull(7) ? string.Empty : r.GetString(7),
            VytvorenoAt = DateTime.Parse(r.GetString(8), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
        };
    }
}
