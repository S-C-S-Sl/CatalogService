namespace Shop.CatalogService.Logic;

public sealed record Price
{
    public Price(decimal amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Der Preis darf nicht negativ sein.");
        }

        Amount = amount;
    }

    public decimal Amount { get; }
}
