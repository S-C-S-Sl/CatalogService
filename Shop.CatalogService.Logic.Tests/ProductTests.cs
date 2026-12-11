namespace Shop.CatalogService.Logic.Tests;

public sealed class ProductTests
{
    private static readonly Guid ProductId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void Constructor_AllValuesAreValid_SetsAllValues()
    {
        var expectedId = ProductId;
        var expectedName = "Kaffee";
        var expectedDescription = "Gemahlen";
        var expectedPrice = 4.99m;

        var actualProduct = new Product(expectedId, expectedName, expectedDescription, new Price(expectedPrice));

        Assert.Equal(expectedId, actualProduct.Id);
        Assert.Equal(expectedName, actualProduct.Name);
        Assert.Equal(expectedDescription, actualProduct.Description);
        Assert.Equal(expectedPrice, actualProduct.Price.Amount);
    }

    [Fact]
    public void Constructor_IdIsEmpty_ThrowsException()
    {
        var emptyId = Guid.Empty;
        var name = "Kaffee";

        var actualException = Record.Exception(() => new Product(emptyId, name, null, new Price(4.99m)));

        Assert.IsType<ArgumentException>(actualException);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_NameIsMissing_ThrowsException(string missingName)
    {
        var price = 4.99m;

        var actualException = Record.Exception(() => new Product(ProductId, missingName, null, new Price(price)));

        Assert.IsType<ArgumentException>(actualException);
    }

    [Fact]
    public void ChangeMetadata_ValuesAreValid_ChangesNameAndDescriptionAndKeepsPrice()
    {
        var expectedName = "Tee";
        var expectedDescription = "Schwarz";
        var expectedPrice = 4.99m;
        var product = new Product(ProductId, "Kaffee", "Gemahlen", new Price(expectedPrice));

        product.ChangeMetadata(expectedName, expectedDescription);

        Assert.Equal(expectedName, product.Name);
        Assert.Equal(expectedDescription, product.Description);
        Assert.Equal(expectedPrice, product.Price.Amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ChangeMetadata_NameIsMissing_ThrowsException(string missingName)
    {
        var product = new Product(ProductId, "Kaffee", "Gemahlen", new Price(4.99m));

        var actualException = Record.Exception(() => product.ChangeMetadata(missingName, "Schwarz"));

        Assert.IsType<ArgumentException>(actualException);
    }

    [Fact]
    public void ChangeMetadata_NameIsMissing_KeepsPreviousValues()
    {
        var expectedName = "Kaffee";
        var expectedDescription = "Gemahlen";
        var product = new Product(ProductId, expectedName, expectedDescription, new Price(4.99m));

        Record.Exception(() => product.ChangeMetadata(" ", "Schwarz"));

        Assert.Equal(expectedName, product.Name);
        Assert.Equal(expectedDescription, product.Description);
    }

    [Fact]
    public void ChangePrice_PriceIsValid_ChangesPriceAndKeepsMetadata()
    {
        var expectedName = "Kaffee";
        var expectedDescription = "Gemahlen";
        var expectedPrice = 5.49m;
        var product = new Product(ProductId, expectedName, expectedDescription, new Price(4.99m));

        product.ChangePrice(new Price(expectedPrice));

        Assert.Equal(expectedPrice, product.Price.Amount);
        Assert.Equal(expectedName, product.Name);
        Assert.Equal(expectedDescription, product.Description);
    }

    [Fact]
    public void ChangePrice_PriceIsMissing_ThrowsException()
    {
        var product = new Product(ProductId, "Kaffee", null, new Price(4.99m));

        var actualException = Record.Exception(() => product.ChangePrice(null!));

        Assert.IsType<ArgumentNullException>(actualException);
    }

    [Fact]
    public void None_NullObject_IsMarkedAsNull()
    {
        var actualProduct = Product.None;

        Assert.True(actualProduct.IsNull);
    }

    [Fact]
    public void Constructor_AllValuesAreValid_IsNotMarkedAsNull()
    {
        var actualProduct = new Product(ProductId, "Kaffee", null, new Price(4.99m));

        Assert.False(actualProduct.IsNull);
    }

    [Fact]
    public void ChangeMetadata_ProductIsNullObject_ChangesNothing()
    {
        var expectedName = string.Empty;
        var product = Product.None;

        product.ChangeMetadata("Tee", "Schwarz");

        Assert.Equal(expectedName, product.Name);
        Assert.Null(product.Description);
    }

    [Fact]
    public void ChangePrice_ProductIsNullObject_ChangesNothing()
    {
        var expectedPrice = 0m;
        var product = Product.None;

        product.ChangePrice(new Price(5.49m));

        Assert.Equal(expectedPrice, product.Price.Amount);
    }
}
