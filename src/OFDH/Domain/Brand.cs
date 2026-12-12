namespace OFDH.Domain;

// UC3 Manage brands and menu items - author 524V0004 (final design class diagram, Figure 27)
public class Brand
{
    public int BrandId { get; set; }
    public string NameVi { get; set; } = "";
    public string NameEn { get; set; } = "";
    public string? Description { get; set; }
    public EntityStatus Status { get; set; } = EntityStatus.Active;
    public List<MenuItem> Items { get; set; } = new();   // whole-part: Brand 1 - 0..* MenuItem

    // Post-condition 5 of UC3: invalid data changes nothing
    public List<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(NameVi)) errors.Add("Vietnamese name is required.");
        if (string.IsNullOrWhiteSpace(NameEn)) errors.Add("English name is required.");
        if (NameVi.Length > 100) errors.Add("Vietnamese name must have at most 100 characters.");
        if (NameEn.Length > 100) errors.Add("English name must have at most 100 characters.");
        if (Description != null && Description.Length > 300) errors.Add("Description must have at most 300 characters.");
        return errors;
    }

    // Post-condition 3: an archived brand also archives its items (A-16)
    public void Archive()
    {
        Status = EntityStatus.Archived;
        foreach (var item in Items) item.Archive();
    }
}
