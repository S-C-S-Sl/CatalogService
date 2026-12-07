namespace CatalogService.Logic;

public sealed class Product
{
    public Product(Guid id, string name, string? description, Price price)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Die Id darf nicht leer sein.", nameof(id));
        }

        EnsureNameIsValid(name);
        ArgumentNullException.ThrowIfNull(price);

        Id = id;
        Name = name;
        Description = description;
        Price = price;
    }

    public Guid Id { get; }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public Price Price { get; private set; }

    public void ChangeMetadata(string name, string? description)
    {
        EnsureNameIsValid(name);

        Name = name;
        Description = description;
    }

    public void ChangePrice(Price newPrice)
    {
        ArgumentNullException.ThrowIfNull(newPrice);

        Price = newPrice;
    }

    private static void EnsureNameIsValid(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Der Name darf nicht leer sein.", nameof(name));
        }
    }
}
