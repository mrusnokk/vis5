using Rdg.Dal;

namespace Rdg.Bl;

public class ObjednavkaSluzba
{
    public List<MaterialRow> Materialy()
    {
        return MaterialRow.FindAll(new UnitOfWork());
    }

    public MaterialRow? NactiMaterial(int id)
    {
        return MaterialRow.Find(id, new UnitOfWork());
    }

    public ZakaznikRow UlozZakaznika(ZakaznikRow zakaznik)
    {
        if (zakaznik is null) throw new ArgumentNullException(nameof(zakaznik));
        zakaznik.Validate();

        var uow = new UnitOfWork();
        if (zakaznik.Id == 0)
        {
            uow.RegisterNew(zakaznik);
        }
        else
        {
            zakaznik.MarkUpdated();
            uow.RegisterModified(zakaznik);
        }
        uow.Commit();
        return zakaznik;
    }

    public ZakaznikRow? NactiZakaznika(int id)
    {
        return ZakaznikRow.Find(id, new UnitOfWork());
    }

    public ObjednavkaRow UlozObjednavku(ObjednavkaRow objednavka)
    {
        if (objednavka is null) throw new ArgumentNullException(nameof(objednavka));
        var uow = new UnitOfWork();
        objednavka.Validate(uow);

        if (objednavka.Id == 0)
        {
            if (objednavka.Number == 0)
            {
                objednavka.Number = OrderNumberGenerator.GetInstance().GetNextNumber();
            }
            if (objednavka.CreatedAt == default)
            {
                objednavka.CreatedAt = DateTime.UtcNow;
            }
            uow.RegisterNew(objednavka);
        }
        else
        {
            objednavka.MarkUpdated();
            uow.RegisterModified(objednavka);
        }

        uow.Commit();
        return objednavka;
    }

    public ObjednavkaRow UpravObjednavku(int id, int sirka, int vyska, int hloubka, string? poznamka = null)
    {
        var uow = new UnitOfWork();
        var objednavka = ObjednavkaRow.Find(id, uow)
            ?? throw new ArgumentException($"Objednávka {id} neexistuje.");

        objednavka.ZmenUdaje(sirka, vyska, hloubka, poznamka);
        uow.RegisterModified(objednavka);
        uow.Commit();
        return objednavka;
    }

    public void PridejPolozku(ObjednavkaRow objednavka, OrderItem polozka)
    {
        if (objednavka is null) throw new ArgumentNullException(nameof(objednavka));
        if (polozka is null) throw new ArgumentNullException(nameof(polozka));

        objednavka.PridejPolozku(polozka);
    }

    public void NastavSlevu(ObjednavkaRow objednavka, DiscountPolicy sleva)
    {
        if (objednavka is null) throw new ArgumentNullException(nameof(objednavka));
        objednavka.Sleva = sleva ?? new NoDiscount();
    }

    public ObjednavkaRow VytvorObjednavku(ZakaznikRow zakaznik, AdresaRow adresa, ObjednavkaRow objednavka)
    {
        var uow = new UnitOfWork();

        zakaznik.Validate();
        adresa.Validate();
        objednavka.Validate(uow);

        var existujici = ZakaznikRow.FindByEmail(zakaznik.Email, uow);

        if (existujici is null)
        {
            adresa.Zakaznik = zakaznik;
            uow.RegisterNew(zakaznik);
            uow.RegisterNew(adresa);
            existujici = zakaznik;
        }
        else if (!existujici.Adresy.Any(a => StejnaAdresa(a, adresa)))
        {
            adresa.ZakaznikId = existujici.Id;
            uow.RegisterNew(adresa);
        }

        objednavka.Zakaznik = existujici;
        objednavka.Stav = Stav.CekaNaPotvrzeni;
        objednavka.VytvorenoAt = DateTime.UtcNow;
        uow.RegisterNew(objednavka);

        uow.Commit();

        return objednavka;
    }

    public ObjednavkaRow Potvrd(int id)
    {
        var uow = new UnitOfWork();

        var objednavka = ObjednavkaRow.Find(id, uow)
            ?? throw new ArgumentException($"Objednávka {id} neexistuje.");

        if (objednavka.Stav != Stav.CekaNaPotvrzeni)
        {
            throw new InvalidOperationException($"Potvrdit lze jen objednávku ve stavu {Stav.CekaNaPotvrzeni}.");
        }

        objednavka.Stav = Stav.Potvrzena;
        objednavka.MarkUpdated();
        uow.RegisterModified(objednavka);
        uow.Commit();

        return objednavka;
    }

    public ObjednavkaRow? NactiObjednavku(int id)
    {
        return ObjednavkaRow.Find(id, new UnitOfWork());
    }

    public List<ObjednavkaRow> VsechnyObjednavky()
    {
        return ObjednavkaRow.FindAll(new UnitOfWork());
    }

    public Money SpoctiCenuObjednavky(ObjednavkaRow objednavka, DiscountPolicy? sleva = null)
    {
        if (objednavka is null) throw new ArgumentNullException(nameof(objednavka));

        var policy = sleva ?? objednavka.Sleva ?? new NoDiscount();
        var mezisoucet = objednavka.SpoctiCenuPolozek();
        return policy.ApplyDiscount(mezisoucet);
    }

    public Money SpoctiCenuObjednavky(ObjednavkaRow objednavka, IPricingStrategy strategie)
    {
        if (objednavka is null) throw new ArgumentNullException(nameof(objednavka));
        if (strategie is null) throw new ArgumentNullException(nameof(strategie));

        return strategie.SpoctiCenu(objednavka);
    }

    public OrderDocument VytvorDokument(ObjednavkaRow objednavka, DocumentCreator creator)
    {
        if (objednavka is null) throw new ArgumentNullException(nameof(objednavka));
        if (creator is null) throw new ArgumentNullException(nameof(creator));

        return creator.CreateDocument(objednavka);
    }

    public OrderNumberGenerator ZiskejGeneratorCisel()
    {
        return OrderNumberGenerator.GetInstance();
    }

    public User? AktualnePrihlasenyUzivatel { get; private set; }

    public User VytvorUzivatele(string username, string password, string role = "Customer")
    {
        if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("Uživatelské jméno nesmí být prázdné.", nameof(username));
        if (string.IsNullOrEmpty(password)) throw new ArgumentException("Heslo nesmí být prázdné.", nameof(password));

        var uow = new UnitOfWork();
        var existujici = User.FindByUsername(username, uow);

        if (existujici is not null)
        {
            throw new InvalidOperationException($"Uživatel se jménem '{username}' již existuje.");
        }

        var salt = PasswordService.GenerateSalt();
        var hash = PasswordService.GetHash(password, salt);

        var user = new User
        {
            Username = username,
            PasswordHash = hash,
            PasswordSalt = salt,
            Role = role
        };

        uow.RegisterNew(user);
        uow.Commit();
        return user;
    }

    public bool Prihlasit(string username, string password)
    {
        var uow = new UnitOfWork();
        var user = User.FindByUsername(username, uow);

        if (user is null || !PasswordService.IsPasswordValid(password, user.PasswordSalt, user.PasswordHash))
        {
            AktualnePrihlasenyUzivatel = null;
            return false;
        }

        AktualnePrihlasenyUzivatel = user;
        return true;
    }

    public void Odhlasit()
    {
        AktualnePrihlasenyUzivatel = null;
    }

    private static bool StejnaAdresa(AdresaRow a, AdresaRow b)
    {
        return string.Equals(a.Ulice, b.Ulice, StringComparison.OrdinalIgnoreCase)
            && string.Equals(a.Mesto, b.Mesto, StringComparison.OrdinalIgnoreCase)
            && string.Equals(a.Psc, b.Psc, StringComparison.OrdinalIgnoreCase);
    }
}
