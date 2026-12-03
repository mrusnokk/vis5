using System.Text.Json.Serialization;
using Rdg.Bl;

namespace Rdg.Dal;

public class User : BaseEntity, IRow
{
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string PasswordSalt { get; set; } = string.Empty;
    public string Role { get; set; } = "Customer";

    [JsonIgnore]
    public UnitOfWork? Uow { get; set; }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Username))
        {
            throw new ArgumentException("Uživatelské jméno nesmí být prázdné.");
        }
        if (string.IsNullOrWhiteSpace(PasswordHash))
        {
            throw new ArgumentException("Hash hesla nesmí být prázdný.");
        }
        if (string.IsNullOrWhiteSpace(PasswordSalt))
        {
            throw new ArgumentException("Sůl hesla nesmí být prázdná.");
        }
    }

    public void Insert()
    {
        Validate();
        Id = Uloziste.ProvedVloz(
            Uow,
            @"INSERT INTO Users (Username, PasswordHash, PasswordSalt, Role)
              VALUES (@Username, @PasswordHash, @PasswordSalt, @Role);
              SELECT last_insert_rowid();",
            p =>
            {
                p.AddWithValue("@Username", Username);
                p.AddWithValue("@PasswordHash", PasswordHash);
                p.AddWithValue("@PasswordSalt", PasswordSalt);
                p.AddWithValue("@Role", Role);
            });
    }

    public void Update()
    {
        Validate();
        MarkUpdated();
        var radky = Uloziste.ProvedPocet(
            Uow,
            @"UPDATE Users
              SET Username = @Username, PasswordHash = @PasswordHash,
                  PasswordSalt = @PasswordSalt, Role = @Role
              WHERE Id = @Id;",
            p =>
            {
                p.AddWithValue("@Username", Username);
                p.AddWithValue("@PasswordHash", PasswordHash);
                p.AddWithValue("@PasswordSalt", PasswordSalt);
                p.AddWithValue("@Role", Role);
                p.AddWithValue("@Id", Id);
            });

        if (radky == 0)
        {
            throw new InvalidOperationException($"Uživatel {Id} neexistuje.");
        }
    }

    public void Delete()
    {
        Uloziste.Proved(
            Uow,
            "DELETE FROM Users WHERE Id = @Id;",
            p => p.AddWithValue("@Id", Id));
    }

    public static User? Find(int id, UnitOfWork uow)
    {
        var zMapy = uow.Mapa.Get<User>(id);
        if (zMapy is not null) return zMapy;

        Uloziste.Users.ZaznamenejCteni();
        var sql = "SELECT Id, Username, PasswordHash, PasswordSalt, Role FROM Users WHERE Id = @Id;";
        var radek = Uloziste.DotazJeden(uow, sql, Mapuj, p => p.AddWithValue("@Id", id));
        return radek is null ? null : uow.Nacteno(radek);
    }

    public static User? FindByUsername(string username, UnitOfWork uow)
    {
        Uloziste.Users.ZaznamenejCteni();
        var sql = "SELECT Id, Username, PasswordHash, PasswordSalt, Role FROM Users WHERE LOWER(Username) = LOWER(@Username) LIMIT 1;";
        var radek = Uloziste.DotazJeden(uow, sql, Mapuj, p => p.AddWithValue("@Username", username));
        return radek is null ? null : uow.Nacteno(radek);
    }

    private static User Mapuj(Microsoft.Data.Sqlite.SqliteDataReader r)
    {
        return new User
        {
            Id = r.GetInt32(0),
            Username = r.GetString(1),
            PasswordHash = r.GetString(2),
            PasswordSalt = r.GetString(3),
            Role = r.GetString(4)
        };
    }
}
