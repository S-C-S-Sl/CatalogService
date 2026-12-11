namespace Shop.CatalogService.Logic.Tests;

public sealed class PriceTests
{
    [Fact]
    public void Constructor_AmountIsValid_SetsAmount()
    {
        var expectedAmount = 4.99m;

        var actualPrice = new Price(expectedAmount);

        Assert.Equal(expectedAmount, actualPrice.Amount);
    }

    [Fact]
    public void Constructor_AmountIsZero_AcceptsAmount()
    {
        var expectedAmount = 0m;

        var actualPrice = new Price(expectedAmount);

        Assert.Equal(expectedAmount, actualPrice.Amount);
    }

    [Fact]
    public void Constructor_AmountIsNegative_ThrowsException()
    {
        var negativeAmount = -0.01m;

        var actualException = Record.Exception(() => new Price(negativeAmount));

        Assert.IsType<ArgumentOutOfRangeException>(actualException);
    }

    [Fact]
    public void Equals_AmountsAreEqual_ReturnsTrue()
    {
        var firstPrice = new Price(4.99m);
        var secondPrice = new Price(4.99m);

        var actualAreEqual = firstPrice.Equals(secondPrice);

        Assert.True(actualAreEqual);
    }
}
