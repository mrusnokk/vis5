using System.Text;
using Rdg.Bl;
using Rdg.Dal;

Console.OutputEncoding = Encoding.UTF8;

var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
var dbFile = Path.Combine(dataDir, "rdg.db");
if (File.Exists(dbFile))
{
    File.Delete(dbFile);
}
Uloziste.Inicializuj(dataDir);

var sluzba = new ObjednavkaSluzba();

var uzivatel1 = sluzba.VytvorUzivatele("petr_svoboda", "Heslo123!", "Customer");
var uzivatel2 = sluzba.VytvorUzivatele("martin_dvorak", "Heslo123!", "Sales");
var uzivatel3 = sluzba.VytvorUzivatele("jindrich_jindrich", "HJHKJH123!", "Production");

Console.WriteLine($"Uzivatele maji ruzne hashe pro stejne heslo: {uzivatel1.PasswordHash != uzivatel2.PasswordHash}");
Console.WriteLine($"Heslo neni v citelne podobe: {!uzivatel1.PasswordHash.Contains("Heslo123!")}");

var uspechPrihlaseni = sluzba.Prihlasit("petr_svoboda", "Heslo123!");
Console.WriteLine($"Prihlaseni spravnym heslem: {uspechPrihlaseni}");
Console.WriteLine($"Prihlaseny uzivatel: {sluzba.AktualnePrihlasenyUzivatel?.Username} ({sluzba.AktualnePrihlasenyUzivatel?.Role})");

var neuspechPrihlaseni = sluzba.Prihlasit("petr_svoboda", "SpatneHeslo");
Console.WriteLine($"Prihlaseni nespravnym heslem: {neuspechPrihlaseni}");
