namespace Rdg.Dal;

public class IdentityMap
{
    private readonly Dictionary<(Type Typ, int Id), object> mapa = new();

    public int Pocet => mapa.Count;

    public T? Get<T>(int id) where T : class
    {
        return mapa.TryGetValue((typeof(T), id), out var objekt) ? (T)objekt : null;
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
