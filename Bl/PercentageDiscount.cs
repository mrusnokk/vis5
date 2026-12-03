namespace Rdg.Bl;

public class PercentageDiscount : DiscountPolicy
{
    public decimal Percentage { get; }

    public PercentageDiscount(decimal percentage)
    {
        if (percentage < 0 || percentage > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(percentage), "Procentní sleva musí být v rozsahu 0 až 100 %.");
        }

        Percentage = percentage;
    }

    public override string Nazev => $"Sleva {Percentage:0.##} %";

    public override Money ApplyDiscount(Money originalPrice)
    {
        if (originalPrice is null)
        {
            throw new ArgumentNullException(nameof(originalPrice));
        }

        var koeficient = 1.0m - (Percentage / 100.0m);
        return originalPrice * koeficient;
    }
}
