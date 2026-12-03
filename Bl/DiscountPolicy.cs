namespace Rdg.Bl;

public abstract class DiscountPolicy
{
    public abstract string Nazev { get; }
    public abstract Money ApplyDiscount(Money originalPrice);
}
