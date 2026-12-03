namespace Rdg.Bl;

public class NoDiscount : DiscountPolicy
{
    public override string Nazev => "Bez slevy (NoDiscount)";

    public override Money ApplyDiscount(Money originalPrice)
    {
        if (originalPrice is null)
        {
            throw new ArgumentNullException(nameof(originalPrice));
        }

        return originalPrice;
    }
}
