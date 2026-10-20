using Rdg.Dal;

namespace Rdg;
public static class Overeni
{
    private static int celkem;
    private static int chyby;

    public static void Spust()
    {
        var adresar = Path.Combine(Path.GetTempPath(), "rdg-overeni-" + Guid.NewGuid().ToString("N"));
        Uloziste.Inicializuj(adresar);

        Console.WriteLine($"Ověření běží nad dočasnými daty: {adresar}");

        var (zakaznik, objednavka) = UnitOfWorkUspesny();
        UnitOfWorkChyba();
        IdentityMapScenar(zakaznik);
        LazyLoadScenar(objednavka);

        Console.WriteLine();
        Console.WriteLine($"Výsledek: {celkem - chyby}/{celkem} kontrol v pořádku.");

        if (chyby > 0)
        {
            Environment.ExitCode = 1;
        }
    }

    private static (ZakaznikRow, ObjednavkaRow) UnitOfWorkUspesny()
    {
        Nadpis("Unit of Work: registrace a úspěšný commit");

        var uow = new UnitOfWork();

        var zakaznik = new ZakaznikRow { Jmeno = "Jan Novák", Email = "jan@example.com" };
        var adresa = new AdresaRow { Ulice = "Hlavní 1", Mesto = "Ostrava", Psc = "70200", Zakaznik = zakaznik };
        var objednavka = new ObjednavkaRow
        {
            MaterialId = 1,
            Sirka = 800,
            Vyska = 2000,
            Hloubka = 400,
            Stav = Dal.Stav.CekaNaPotvrzeni,
            VytvorenoAt = DateTime.UtcNow,
            Zakaznik = zakaznik
        };

        uow.RegisterNew(zakaznik);
        uow.RegisterNew(adresa);
        uow.RegisterNew(objednavka);

        Kontrola("zaregistrovány 3 nové objekty", uow.PocetNovych == 3);
        Kontrola("před commit se nic nezapsalo", Pocty() == (0, 0, 0));

        uow.Commit();

        Kontrola("po commit je uloženo 1 zákazník, 1 adresa, 1 objednávka", Pocty() == (1, 1, 1));
        Kontrola("adresa i objednávka odkazují na uloženého zákazníka",
            zakaznik.Id > 0 && adresa.ZakaznikId == zakaznik.Id && objednavka.ZakaznikId == zakaznik.Id);

        return (zakaznik, objednavka);
    }

    private static void UnitOfWorkChyba()
    {
        Nadpis("Unit of Work: chyba při zápisu, rollback");

        var uow = new UnitOfWork();

        var zakaznik = new ZakaznikRow { Jmeno = "Eva Nováková", Email = "eva@example.com" };
        var adresa = new AdresaRow { Ulice = "Krátká 2", Mesto = "Brno", Psc = "60200", Zakaznik = zakaznik };
        var objednavka = new ObjednavkaRow
        {
            MaterialId = 999,
            Sirka = 500,
            Vyska = 500,
            Hloubka = 500,
            Stav = Dal.Stav.CekaNaPotvrzeni,
            VytvorenoAt = DateTime.UtcNow,
            Zakaznik = zakaznik
        };

        uow.RegisterNew(zakaznik);
        uow.RegisterNew(adresa);
        uow.RegisterNew(objednavka);

        var pred = Pocty();
        var vyjimka = false;

        try
        {
            uow.Commit();
        }
        catch (Exception)
        {
            vyjimka = true;
        }

        Kontrola("commit selhal s výjimkou", vyjimka);
        Kontrola("databáze je po rollbacku v původním stavu (zákazník ani adresa se neuložily)", Pocty() == pred);
    }

    private static void IdentityMapScenar(ZakaznikRow zakaznik)
    {
        Nadpis("Identity Map");

        var uow = new UnitOfWork();
        var pred = Uloziste.Zakaznici.PocetCteni;

        var a = ZakaznikRow.Find(zakaznik.Id, uow);
        var poPrvnim = Uloziste.Zakaznici.PocetCteni;
        var b = ZakaznikRow.Find(zakaznik.Id, uow);
        var poDruhem = Uloziste.Zakaznici.PocetCteni;

        Kontrola("první načtení přečte data z databáze", a is not null && poPrvnim == pred + 1);
        Kontrola("dvě načtení stejného ID vrátí stejnou instanci", ReferenceEquals(a, b));
        Kontrola("druhé načtení už databázi nečte", poDruhem == poPrvnim);

        var jinaUow = new UnitOfWork();
        var c = ZakaznikRow.Find(zakaznik.Id, jinaUow);
        Kontrola("v jiné Unit of Work vznikne jiná instance (mapa není globální)", !ReferenceEquals(a, c));
    }

    private static void LazyLoadScenar(ObjednavkaRow ulozena)
    {
        Nadpis("Lazy Load");

        var uow = new UnitOfWork();
        var zakazniciPred = Uloziste.Zakaznici.PocetCteni;

        var objednavka = ObjednavkaRow.Find(ulozena.Id, uow)!;

        Kontrola("po načtení objednávky se zákazník nenačítá",
            !objednavka.ZakaznikNacten && Uloziste.Zakaznici.PocetCteni == zakazniciPred);

        var zakaznik = objednavka.Zakaznik;
        var poPrvnim = Uloziste.Zakaznici.PocetCteni;

        Kontrola("první přístup k zákazníkovi data načte", zakaznik is not null && poPrvnim == zakazniciPred + 1);

        _ = objednavka.Zakaznik;
        Kontrola("opakovaný přístup už nenačítá", Uloziste.Zakaznici.PocetCteni == poPrvnim);

        var adresyPred = Uloziste.Adresy.PocetCteni;
        Kontrola("adresy zákazníka se zatím nenačetly", zakaznik is not null && !zakaznik.AdresyNactene && adresyPred == Uloziste.Adresy.PocetCteni);

        var adresy = zakaznik!.Adresy;
        Kontrola("první přístup k adresám je načte", adresy.Count == 1 && Uloziste.Adresy.PocetCteni == adresyPred + 1);

        _ = zakaznik.Adresy;
        Kontrola("opakovaný přístup k adresám už nenačítá", Uloziste.Adresy.PocetCteni == adresyPred + 1);

        Kontrola("Lazy Load používá Identity Map (stejná instance zákazníka)",
            ReferenceEquals(zakaznik, ZakaznikRow.Find(zakaznik.Id, uow)));
    }

    private static (int, int, int) Pocty()
    {
        return (Uloziste.Zakaznici.Pocet(), Uloziste.Adresy.Pocet(), Uloziste.Objednavky.Pocet());
    }

    private static void Nadpis(string text)
    {
        Console.WriteLine();
        Console.WriteLine($"--- {text} ---");
    }

    private static void Kontrola(string popis, bool ok)
    {
        celkem++;

        if (!ok)
        {
            chyby++;
        }

        Console.WriteLine($"  [{(ok ? "OK" : "CHYBA")}] {popis}");
    }
}
