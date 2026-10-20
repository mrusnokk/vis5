using Rdg.Dal;

namespace Rdg.Bl;

public class ObjednavkaSluzba
{
    public List<MaterialRow> Materialy()
    {
        return MaterialRow.FindAll(new UnitOfWork());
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

    private static bool StejnaAdresa(AdresaRow a, AdresaRow b)
    {
        return string.Equals(a.Ulice, b.Ulice, StringComparison.OrdinalIgnoreCase)
            && string.Equals(a.Mesto, b.Mesto, StringComparison.OrdinalIgnoreCase)
            && string.Equals(a.Psc, b.Psc, StringComparison.OrdinalIgnoreCase);
    }
}
