using Microsoft.Data.Sqlite;

namespace Rdg.Dal;

public static class Uloziste
{
    public static string ConnectionString { get; private set; } = string.Empty;

    public static DbTabulka<ZakaznikRow> Zakaznici { get; private set; } = null!;
    public static DbTabulka<AdresaRow> Adresy { get; private set; } = null!;
    public static DbTabulka<MaterialRow> Materialy { get; private set; } = null!;
    public static DbTabulka<ObjednavkaRow> Objednavky { get; private set; } = null!;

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
                Jmeno TEXT NOT NULL,
                Email TEXT NOT NULL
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
        ";
        cmd.ExecuteNonQuery();
    }

    private static void NaplnVychoziData()
    {
        if (Materialy.Pocet() == 0)
        {
            using var conn = OtevriSpojeni();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Materialy (Id, Nazev) VALUES (1, 'Dub');
                INSERT INTO Materialy (Id, Nazev) VALUES (2, 'Smrk');
                INSERT INTO Materialy (Id, Nazev) VALUES (3, 'Kov');
                INSERT INTO Materialy (Id, Nazev) VALUES (4, 'Sklo');
            ";
            cmd.ExecuteNonQuery();
        }
    }
}
