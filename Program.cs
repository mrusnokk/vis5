using System.Text;
using Rdg.Dal;

Console.OutputEncoding = Encoding.UTF8;

var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
Uloziste.Inicializuj(dataDir);

Console.WriteLine("Ulozeni fyzicke osoby");
var osoba = new PersonCustomerRow
{
    FirstName = "Jan",
    LastName = "Novak",
    BirthDate = new DateTime(1990, 5, 15),
    Email = "jan.novak@email.cz",
    Phone = "+420 777 111 222",
    BillingAddress = "Lipová 12, Olomouc"
};

var uow = new UnitOfWork();
uow.RegisterNew(osoba);
uow.Commit();

Console.WriteLine($"Osoba ulozena do spolecne tabulky Zakaznici:");
Console.WriteLine($"  ID = {osoba.Id}, Typ = {osoba.TypZakaznika}, Jmeno = {osoba.FirstName} {osoba.LastName}, Narozen = {osoba.BirthDate:d}");
Console.WriteLine();

Console.WriteLine("Ulozeni firmy");
var firma = new CompanyCustomerRow
{
    CompanyName = "Truhlářství s.r.o.",
    ICO = "12345678",
    DIC = "CZ12345678",
    ContactPerson = "Ing. Karel Dub",
    Email = "info@truhlarstvi.cz",
    Phone = "+420 608 999 888",
    BillingAddress = "Průmyslová 5, Ostrava"
};

var uow2 = new UnitOfWork();
uow2.RegisterNew(firma);
uow2.Commit();

Console.WriteLine($"Firma ulozena do spolecne tabulky Zakaznici:");
Console.WriteLine($"  ID = {firma.Id}, Typ = {firma.TypZakaznika}, Nazev = {firma.CompanyName}, ICO = {firma.ICO}, Kontakt = {firma.ContactPerson}");
Console.WriteLine();

Console.WriteLine("Nacteni z DB podle ID");
var uowHledani = new UnitOfWork();

var nacteny1 = ZakaznikRow.Find(osoba.Id, uowHledani);
Console.WriteLine($"Nacteno ID {osoba.Id}: trida '{nacteny1?.GetType().Name}'");
if (nacteny1 is PersonCustomerRow p)
{
    Console.WriteLine($"PersonCustomer: {p.FirstName} {p.LastName}, Email: {p.Email}");
}

var nacteny2 = ZakaznikRow.Find(firma.Id, uowHledani);
Console.WriteLine($"Nacteno ID {firma.Id}: trida '{nacteny2?.GetType().Name}'");
if (nacteny2 is CompanyCustomerRow c)
{
    Console.WriteLine($"CompanyCustomer: {c.CompanyName}, ICO: {c.ICO}, Kontakt: {c.ContactPerson}");
}
Console.WriteLine();

Console.WriteLine("Napojeni na objednavky");
var uowObj = new UnitOfWork();
var materialDub = MaterialRow.Find(1, uowObj)!;

var objOsoby = new ObjednavkaRow
{
    Zakaznik = osoba,
    Material = materialDub,
    Sirka = 600,
    Vyska = 900,
    Hloubka = 350,
    Poznamka = "Stolek pro fyzickou osobu",
    Stav = Stav.CekaNaPotvrzeni,
    VytvorenoAt = DateTime.UtcNow
};

var objFirmy = new ObjednavkaRow
{
    Zakaznik = firma,
    Material = materialDub,
    Sirka = 2000,
    Vyska = 750,
    Hloubka = 1000,
    Poznamka = "Stul pro firmu",
    Stav = Stav.CekaNaPotvrzeni,
    VytvorenoAt = DateTime.UtcNow
};

uowObj.RegisterNew(objOsoby);
uowObj.RegisterNew(objFirmy);
uowObj.Commit();

Console.WriteLine($"Vytvorena objednavka {objOsoby.Id} s vazbou na ZakaznikId={objOsoby.ZakaznikId} (osoba)");
Console.WriteLine($"Vytvorena objednavka {objFirmy.Id} s vazbou na ZakaznikId={objFirmy.ZakaznikId} (firma)");
Console.WriteLine();


Console.WriteLine("Overeni po znovunacteni objednavek z DB");
var uowOver = new UnitOfWork();
var nactenaObj1 = ObjednavkaRow.Find(objOsoby.Id, uowOver)!;
var nactenaObj2 = ObjednavkaRow.Find(objFirmy.Id, uowOver)!;

Console.WriteLine($"Objednavka {nactenaObj1.Id}: Zakaznik je typu '{nactenaObj1.Zakaznik.GetType().Name}', Jmeno: {nactenaObj1.Zakaznik.Jmeno}");
Console.WriteLine($"Objednavka {nactenaObj2.Id}: Zakaznik je typu '{nactenaObj2.Zakaznik.GetType().Name}', Jmeno: {nactenaObj2.Zakaznik.Jmeno}");
