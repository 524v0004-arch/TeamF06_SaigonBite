using OFDH.Domain;

namespace OFDH.Models;

// UC3 view models - author 524V0004
public class CatalogueViewModel
{
    public List<Brand> Brands { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public Brand? NewBrand { get; set; }   // keeps the typed values when validation fails
}

public class ItemFormViewModel
{
    public Brand Brand { get; set; } = new();
    public MenuItem Item { get; set; } = new();
    public bool IsNew { get; set; }
    public string PriceText { get; set; } = "";
    public List<string> Errors { get; set; } = new();
}

public class ConfirmArchiveViewModel
{
    public string Kind { get; set; } = "";   // "brand" or "item"
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int ActiveItems { get; set; }      // items that a brand archive will also archive
}
