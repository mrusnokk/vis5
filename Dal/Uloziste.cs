using Microsoft.Data.Sqlite;

namespace Rdg.Dal;

public static class Uloziste
{
    public static string ConnectionString { get; private set; } = string.Empty;

    public static DbTabulka<ZakaznikRow> Zakaznici { get; private set; } = null!;
    public static DbTabulka<AdresaRow> Adresy { get; private set; } = null!;
    public static DbTabulka<MaterialRow> Materialy { get; private set; } = null!;
    public static DbTabulka<ObjednavkaRow> Objednavky { get; private set; } = null!;
    public static DbTabulka<PovrchovaUpravaRow> PovrchoveUpravy { get; private set; } = null!;
    public static DbTabulka<User> Users { get; private set; } = null!;

    public static void Inicializuj(string cesta)
    {
        string dbCesta;
        if (cesta.EndsWith(".db", StringComparison.OrdinalIgnoreCase) || cesta.EndsWith(".sqlite", StringComparison.OrdinalIgnoreCase))
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(cesta));
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            dbCesta = Path.GetFullPath(cesta);
        }
        else
        {
            Directory.CreateDirectory(cesta);
            dbCesta = Path.Combine(Path.GetFullPath(cesta), "rdg.db");
        }

        ConnectionString = $"Data Source={dbCesta};";

        Zakaznici = new DbTabulka<ZakaznikRow>("Zakaznici");
        Adresy = new DbTabulka<AdresaRow>("Adresy");
        Materialy = new DbTabulka<MaterialRow>("Materialy");
        Objednavky = new DbTabulka<ObjednavkaRow>("Objednavky");
        PovrchoveUpravy = new DbTabulka<PovrchovaUpravaRow>("PovrchoveUpravy");
        Users = new DbTabulka<User>("Users");

        VytvorTabulky();
        NaplnVychoziData();
    }

    public static SqliteConnection OtevriSpojeni()
    {
        var conn = new SqliteConnection(ConnectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys = ON;";
        cmd.ExecuteNonQuery();

        return conn;
    }

    public static (SqliteCommand Prikaz, bool VlastniSpojeni) VytvorPrikaz(UnitOfWork? uow, string sql)
    {
        if (uow?.Spojeni != null)
        {
            var cmd = uow.Spojeni.CreateCommand();
            cmd.Transaction = uow.Transakce;
            cmd.CommandText = sql;
            return (cmd, false);
        }
        else
        {
            var conn = OtevriSpojeni();
            var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            return (cmd, true);
        }
    }

    public static void Proved(UnitOfWork? uow, string sql, Action<SqliteParameterCollection>? parametry = null)
    {
        var (cmd, vlastniSpojeni) = VytvorPrikaz(uow, sql);
        try
        {
            parametry?.Invoke(cmd.Parameters);
            cmd.ExecuteNonQuery();
        }
        finally
        {
            cmd.Dispose();
            if (vlastniSpojeni)
            {
                cmd.Connection?.Dispose();
            }
        }
    }

    public static int ProvedPocet(UnitOfWork? uow, string sql, Action<SqliteParameterCollection>? parametry = null)
    {
        var (cmd, vlastniSpojeni) = VytvorPrikaz(uow, sql);
        try
        {
            parametry?.Invoke(cmd.Parameters);
            return cmd.ExecuteNonQuery();
        }
        finally
        {
            cmd.Dispose();
            if (vlastniSpojeni)
            {
                cmd.Connection?.Dispose();
            }
        }
    }

    public static int ProvedVloz(UnitOfWork? uow, string sql, Action<SqliteParameterCollection>? parametry = null)
    {
        var (cmd, vlastniSpojeni) = VytvorPrikaz(uow, sql);
        try
        {
            parametry?.Invoke(cmd.Parameters);
            var vysledek = cmd.ExecuteScalar();
            return Convert.ToInt32(vysledek);
        }
        finally
        {
            cmd.Dispose();
            if (vlastniSpojeni)
            {
                cmd.Connection?.Dispose();
            }
        }
    }

    public static T? DotazJeden<T>(UnitOfWork? uow, string sql, Func<SqliteDataReader, T> mapuj, Action<SqliteParameterCollection>? parametry = null) where T : class
    {
        var (cmd, vlastniSpojeni) = VytvorPrikaz(uow, sql);
        try
        {
            parametry?.Invoke(cmd.Parameters);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return mapuj(reader);
            }
            return null;
        }
        finally
        {
            cmd.Dispose();
            if (vlastniSpojeni)
            {
                cmd.Connection?.Dispose();
            }
        }
    }

    public static List<T> DotazVsechny<T>(UnitOfWork? uow, string sql, Func<SqliteDataReader, T> mapuj, Action<SqliteParameterCollection>? parametry = null)
    {
        var (cmd, vlastniSpojeni) = VytvorPrikaz(uow, sql);
        var vysledek = new List<T>();
        try
        {
            parametry?.Invoke(cmd.Parameters);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                vysledek.Add(mapuj(reader));
            }
            return vysledek;
        }
        finally
        {
            cmd.Dispose();
            if (vlastniSpojeni)
            {
                cmd.Connection?.Dispose();
            }
        }
    }

    private static void VytvorTabulky()
    {
        using var conn = OtevriSpojeni();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Materialy (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nazev TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Zakaznici (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TypZakaznika TEXT NOT NULL DEFAULT 'P',
                Email TEXT NOT NULL,
                Phone TEXT,
                BillingAddress TEXT,
                FirstName TEXT,
                LastName TEXT,
                BirthDate TEXT,
                CompanyName TEXT,
                ICO TEXT,
                DIC TEXT,
                ContactPerson TEXT
            );

            CREATE TABLE IF NOT EXISTS Adresy (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ZakaznikId INTEGER NOT NULL,
                Ulice TEXT NOT NULL,
                Mesto TEXT NOT NULL,
                Psc TEXT NOT NULL,
                FOREIGN KEY (ZakaznikId) REFERENCES Zakaznici(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS Objednavky (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ZakaznikId INTEGER NOT NULL,
                MaterialId INTEGER NOT NULL,
                Sirka INTEGER NOT NULL,
                Vyska INTEGER NOT NULL,
                Hloubka INTEGER NOT NULL,
                Poznamka TEXT NOT NULL,
                Stav TEXT NOT NULL,
                VytvorenoAt TEXT NOT NULL,
                FOREIGN KEY (ZakaznikId) REFERENCES Zakaznici(Id), 
                FOREIGN KEY (MaterialId) REFERENCES Materialy(Id)
            );

            CREATE TABLE IF NOT EXISTS PovrchoveUpravy (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nazev TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS MaterialPovrchy (
                MaterialId INTEGER NOT NULL,
                PovrchovaUpravaId INTEGER NOT NULL,
                PRIMARY KEY (MaterialId, PovrchovaUpravaId),
                FOREIGN KEY (MaterialId) REFERENCES Materialy(Id) ON DELETE CASCADE,
                FOREIGN KEY (PovrchovaUpravaId) REFERENCES PovrchoveUpravy(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                PasswordSalt TEXT NOT NULL,
                Role TEXT NOT NULL
            );
        ";
        cmd.ExecuteNonQuery();

        MigrujTabulkuZakaznici(conn);
    }

    private static void MigrujTabulkuZakaznici(SqliteConnection conn)
    {
        var sloupce = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(Zakaznici);";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                sloupce.Add(reader.GetString(1));
            }
        }

        if (sloupce.Count > 0 && !sloupce.Contains("TypZakaznika"))
        {
            var sloupceKPridani = new (string Nazev, string Typ)[]
            {
                ("TypZakaznika", "TEXT NOT NULL DEFAULT 'P'"),
                ("Phone", "TEXT"),
                ("BillingAddress", "TEXT"),
                ("FirstName", "TEXT"),
                ("LastName", "TEXT"),
                ("BirthDate", "TEXT"),
                ("CompanyName", "TEXT"),
                ("ICO", "TEXT"),
                ("DIC", "TEXT"),
                ("ContactPerson", "TEXT")
            };

            foreach (var (nazev, typ) in sloupceKPridani)
            {
                if (!sloupce.Contains(nazev))
                {
                    using var alterCmd = conn.CreateCommand();
                    alterCmd.CommandText = $"ALTER TABLE Zakaznici ADD COLUMN {nazev} {typ};";
                    alterCmd.ExecuteNonQuery();
                }
            }
        }
    }

    private static void NaplnVychoziData()
    {
        using var conn = OtevriSpojeni();

        if (Materialy.Pocet() == 0)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Materialy (Id, Nazev) VALUES (1, 'Dub');
                INSERT INTO Materialy (Id, Nazev) VALUES (2, 'Smrk');
                INSERT INTO Materialy (Id, Nazev) VALUES (3, 'Kov');
                INSERT INTO Materialy (Id, Nazev) VALUES (4, 'Sklo');
            ";
            cmd.ExecuteNonQuery();
        }

        if (PovrchoveUpravy.Pocet() == 0)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO PovrchoveUpravy (Id, Nazev) VALUES (1, 'Lakovaný');
                INSERT INTO PovrchoveUpravy (Id, Nazev) VALUES (2, 'Matný');
                INSERT INTO PovrchoveUpravy (Id, Nazev) VALUES (3, 'Olejovaný');
            ";
            cmd.ExecuteNonQuery();
        }
    }
}
