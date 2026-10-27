namespace Rdg.Dal;

public class IdentityMap
{
    private readonly Dictionary<(Type Typ, int Id), object> mapa = new();

    public int Pocet => mapa.Count;

    public T? Get<T>(int id) where T : class
    {
        if (mapa.TryGetValue((typeof(T), id), out var objekt))
        {
            return (T)objekt;
        }

        // Podpora pro dědičnost (např. hledáme ZakaznikRow a v mapě je uložen PersonCustomerRow)
        foreach (var entry in mapa)
        {
            if (entry.Key.Id == id && entry.Value is T matching)
            {
                return matching;
            }
        }

        return null;
    }

    public void Add(int id, object objekt)
    {
        mapa[(objekt.GetType(), id)] = objekt;
    }

    public void Remove(int id, object objekt)
    {
        mapa.Remove((objekt.GetType(), id));
    }

    public void Clear()
    {
        mapa.Clear();
    }
}
