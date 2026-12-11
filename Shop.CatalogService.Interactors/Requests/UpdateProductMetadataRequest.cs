using System.ComponentModel.DataAnnotations;

namespace Shop.CatalogService.Interactors.Requests;

/// <summary>Eingabe zum Ändern von Name und Beschreibung eines Produkts.</summary>
/// <param name="Name">Neuer Name des Produkts.</param>
/// <param name="Description">Neue Beschreibung, kann fehlen.</param>
public sealed record UpdateProductMetadataRequest(

    [Required, StringLength(200, MinimumLength = 1)]
    string Name,

    [StringLength(2000)]
    string? Description);
