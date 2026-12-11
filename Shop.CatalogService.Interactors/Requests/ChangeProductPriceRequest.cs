using System.ComponentModel.DataAnnotations;

namespace Shop.CatalogService.Interactors.Requests;

/// <summary>Eingabe zum Ändern des Preises eines Produkts.</summary>
/// <param name="Price">Neuer Preis des Produkts.</param>
public sealed record ChangeProductPriceRequest(

    [Required, Range(typeof(decimal), "0", "79228162514264337593543950335")]
    decimal? Price);
