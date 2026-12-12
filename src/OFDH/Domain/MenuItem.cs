namespace OFDH.Domain;

// UC3 Manage brands and menu items - author 524V0004 (final design class diagram, Figure 27)
public class MenuItem
{
    public int ItemId { get; set; }
    public int BrandId { get; set; }
    public string NameVi { get; set; } = "";
    public string NameEn { get; set; } = "";
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; } = true;   // chain-wide on/off flag (A-16)
    public EntityStatus Status { get; set; } = EntityStatus.Active;
    public string BrandName { get; set; } = "";   // display helper for UC1 (not stored in MenuItem)

    // Post-condition 5 of UC3: invalid data changes nothing. Money is whole VND (A-18).
    public List<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(NameVi)) errors.Add("Vietnamese name is required.");
        if (string.IsNullOrWhiteSpace(NameEn)) errors.Add("English name is required.");
        if (NameVi.Length > 100) errors.Add("Vietnamese name must have at most 100 characters.");
        if (NameEn.Length > 100) errors.Add("English name must have at most 100 characters.");
        if (Price <= 0) errors.Add("Price must be above 0.");
        else if (Price != decimal.Truncate(Price)) errors.Add("Price must be in whole VND.");
        else if (Price >= 1_000_000_000_000m) errors.Add("Price is too large.");
        return errors;
    }

    // Post-condition 2: the stored fields equal the submitted valid values
    public void Update(string nameVi, string nameEn, decimal price)
    {
        NameVi = nameVi; NameEn = nameEn; Price = price;
    }

    public void SetAvailable(bool v) => IsAvailable = v;

    // Post-condition 3: archived items are hidden from customers but kept for past orders
    public void Archive() => Status = EntityStatus.Archived;

    // Used by UC1 later: an item can be ordered only when Active and available
    public bool IsOrderable() => Status == EntityStatus.Active && IsAvailable;
}
