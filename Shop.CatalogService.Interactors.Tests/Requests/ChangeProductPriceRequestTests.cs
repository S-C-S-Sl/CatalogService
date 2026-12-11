using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Shop.CatalogService.Interactors.Requests;

namespace Shop.CatalogService.Interactors.Tests.Requests;

public sealed class ChangeProductPriceRequestTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("4.99")]
    public void Validate_PriceIsNotNegative_IsValid(string priceText)
    {
        var price = decimal.Parse(priceText, System.Globalization.CultureInfo.InvariantCulture);

        var actualResults = Validate(price);

        Assert.Empty(actualResults);
    }

    [Fact]
    public void Validate_PriceIsNegative_IsRejected()
    {
        var negativePrice = -0.01m;

        var actualResults = Validate(negativePrice);

        Assert.NotEmpty(actualResults);
    }

    [Fact]
    public void Validate_PriceIsMissing_IsRejected()
    {
        var actualResults = Validate(null);

        Assert.NotEmpty(actualResults);
    }

    private static List<ValidationResult> Validate(decimal? price)
    {
        var priceParameter = typeof(ChangeProductPriceRequest).GetConstructors().Single().GetParameters().Single();
        var validationAttributes = priceParameter.GetCustomAttributes<ValidationAttribute>();
        var validationContext = new ValidationContext(new object()) { MemberName = nameof(ChangeProductPriceRequest.Price) };
        var results = new List<ValidationResult>();

        Validator.TryValidateValue(price!, validationContext, results, validationAttributes);

        return results;
    }
}
