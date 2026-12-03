namespace Rdg.Bl;

public class OrderNumberGenerator
{
    private static OrderNumberGenerator? instance;
    private static readonly object padlock = new();
    private int lastNumber;

    private OrderNumberGenerator(int startNumber = 1000)
    {
        lastNumber = startNumber;
    }

    public static OrderNumberGenerator GetInstance()
    {
        if (instance is null)
        {
            lock (padlock)
            {
                instance ??= new OrderNumberGenerator();
            }
        }

        return instance;
    }

    public int GetNextNumber()
    {
        lock (padlock)
        {
            lastNumber++;
            return lastNumber;
        }
    }
}
