using Microsoft.Data.Sqlite;

namespace Rdg.Dal;

public class UnitOfWork
{
    private readonly List<IRow> noveObjekty = new();
    private readonly List<IRow> zmeneneObjekty = new();
    private readonly List<IRow> odstraneneObjekty = new();

    public IdentityMap Mapa { get; } = new();

    public SqliteConnection? Spojeni { get; private set; }
    public SqliteTransaction? Transakce { get; private set; }

    public int PocetNovych => noveObjekty.Count;
    public int PocetZmenenych => zmeneneObjekty.Count;
    public int PocetOdstranenych => odstraneneObjekty.Count;

    public void RegisterNew(IRow row)
    {
        row.Uow = this;

        if (!noveObjekty.Contains(row))
        {
            noveObjekty.Add(row);
        }
    }

    public void RegisterModified(IRow row)
    {
        row.Uow = this;

        if (noveObjekty.Contains(row) || zmeneneObjekty.Contains(row))
        {
            return;
        }

        zmeneneObjekty.Add(row);
    }

    public void RegisterRemoved(IRow row)
    {
        row.Uow = this;

        if (noveObjekty.Remove(row))
        {
            return;
        }

        zmeneneObjekty.Remove(row);

        if (!odstraneneObjekty.Contains(row))
        {
            odstraneneObjekty.Add(row);
        }
    }

    public T Nacteno<T>(T row) where T : class, IRow
    {
        var existujici = Mapa.Get<T>(row.Id);

        if (existujici is not null)
        {
            return existujici;
        }

        row.Uow = this;
        Mapa.Add(row.Id, row);
        return row;
    }

    public void Rollback()
    {
        Vycisti();
    }

    public void Commit()
    {
        using var spojeni = Uloziste.OtevriSpojeni();
        using var tx = spojeni.BeginTransaction();
        Spojeni = spojeni;
        Transakce = tx;

        try
        {
            foreach (var row in noveObjekty)
            {
                row.Insert();
            }

            foreach (var row in zmeneneObjekty)
            {
                row.Update();
            }

            foreach (var row in odstraneneObjekty)
            {
                row.Delete();
            }

            tx.Commit();
        }
        catch
        {
            try
            {
                tx.Rollback();
            }
            catch
            {
                // Ignore rollback exceptions if transaction already rolled back
            }

            Vycisti();
            Mapa.Clear();
            throw;
        }
        finally
        {
            Transakce = null;
            Spojeni = null;
        }

        foreach (var row in noveObjekty)
        {
            Mapa.Add(row.Id, row);
        }

        foreach (var row in odstraneneObjekty)
        {
            Mapa.Remove(row.Id, row);
        }

        Vycisti();
    }

    private void Vycisti()
    {
        noveObjekty.Clear();
        zmeneneObjekty.Clear();
        odstraneneObjekty.Clear();
    }
}
