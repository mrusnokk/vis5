namespace Rdg.Dal;

public class DbTabulka<T>
{
    private readonly string nazevTabulky;

    public DbTabulka(string nazevTabulky)
    {
        this.nazevTabulky = nazevTabulky;
    }

    public int PocetCteni { get; private set; }

    public void ZaznamenejCteni()
    {
        PocetCteni++;
    }

    public int Pocet()
    {
        using var spojeni = Uloziste.OtevriSpojeni();
        using var cmd = spojeni.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM {nazevTabulky};";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
}
