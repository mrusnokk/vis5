namespace Rdg.Bl;

public sealed class Money : IEquatable<Money>
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency = "CZK")
    {
        if (amount < 0)
        {
            throw new ArgumentException("Částka peněz nesmí být záporná.", nameof(amount));
        }

        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException("Měna musí být platně uvedena.", nameof(currency));
        }

        Amount = amount;
        Currency = currency.Trim().ToUpperInvariant();
    }

    public static Money Zero(string currency = "CZK") => new(0m, currency);

    public static Money operator +(Money a, Money b)
    {
        if (a is null) throw new ArgumentNullException(nameof(a));
        if (b is null) throw new ArgumentNullException(nameof(b));

        if (!string.Equals(a.Currency, b.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Nelze sčítat peněžní částky v různých měnách: '{a.Currency}' a '{b.Currency}'.");
        }

        return new Money(a.Amount + b.Amount, a.Currency);
    }

    public static Money operator -(Money a, Money b)
    {
        if (a is null) throw new ArgumentNullException(nameof(a));
        if (b is null) throw new ArgumentNullException(nameof(b));

        if (!string.Equals(a.Currency, b.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Nelze odčítat peněžní částky v různých měnách: '{a.Currency}' a '{b.Currency}'.");
        }

        if (a.Amount < b.Amount)
        {
            throw new InvalidOperationException("Výsledná částka nesmí být záporná.");
        }

        return new Money(a.Amount - b.Amount, a.Currency);
    }

    public static Money operator *(Money a, int quantity)
    {
        if (a is null) throw new ArgumentNullException(nameof(a));
        if (quantity < 0) throw new ArgumentException("Množství nesmí být záporné.", nameof(quantity));

        return new Money(a.Amount * quantity, a.Currency);
    }

    public static Money operator *(int quantity, Money a) => a * quantity;

    public static Money operator *(Money a, decimal multiplier)
    {
        if (a is null) throw new ArgumentNullException(nameof(a));
        if (multiplier < 0) throw new ArgumentException("Násobitel nesmí být záporný.", nameof(multiplier));

        var vysledek = Math.Round(a.Amount * multiplier, 2, MidpointRounding.AwayFromZero);
        return new Money(vysledek, a.Currency);
    }

    public static Money operator *(decimal multiplier, Money a) => a * multiplier;

    public Money Add(Money other) => this + other;

    public Money Subtract(Money other) => this - other;

    public Money Multiply(int quantity) => this * quantity;

    public Money Multiply(decimal multiplier) => this * multiplier;

    public bool Equals(Money? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return Amount == other.Amount && string.Equals(Currency, other.Currency, StringComparison.OrdinalIgnoreCase);
    }

    public override bool Equals(object? obj) => obj is Money other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Amount, Currency.ToUpperInvariant());

    public static bool operator ==(Money? left, Money? right) => Equals(left, right);

    public static bool operator !=(Money? left, Money? right) => !Equals(left, right);

    public override string ToString() => $"{Amount:N2} {Currency}";
}
