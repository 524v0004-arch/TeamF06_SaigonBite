using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using OFDH.DataAccess;
using OFDH.Domain;
using OFDH.Models;

namespace OFDH.Controllers;

// UC3 Manage brands and menu items - author 524V0004
// The admin is assumed signed in (A-17). "Delete" means archive (A-16). Archived rows are read-only (A-21).
public class CatalogueController : Controller
{
    private readonly BrandDA _brands;
    private readonly MenuItemDA _items;

    public CatalogueController(BrandDA brands, MenuItemDA items)
    {
        _brands = brands; _items = items;
    }

    private CatalogueViewModel LoadCatalogue()
    {
        var brands = _brands.FindAll();
        foreach (var b in brands) b.Items = _items.FindByBrand(b.BrandId);
        return new CatalogueViewModel { Brands = brands };
    }

    private static bool IsDuplicate(SqlException ex) => ex.Number == 2627 || ex.Number == 2601;

    private static bool TryParsePrice(string? text, out decimal price) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out price);

    // openCatalogue()
    public IActionResult Index() => View(LoadCatalogue());

    // createBrand(nameVi, nameEn, description)
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CreateBrand(string? nameVi, string? nameEn, string? description)
    {
        var b = new Brand
        {
            NameVi = (nameVi ?? "").Trim(),
            NameEn = (nameEn ?? "").Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
        };
        var errors = b.Validate();                                   // exception 4a
        if (errors.Count == 0 && _brands.ExistsName(b.NameEn))
            errors.Add("A brand with this English name already exists.");
        if (errors.Count == 0)
        {
            try { _brands.Insert(b); }
            catch (SqlException ex) when (IsDuplicate(ex)) { errors.Add("A brand with this English name already exists."); }
        }
        if (errors.Count > 0)
        {
            var vm = LoadCatalogue();
            vm.Errors = errors; vm.NewBrand = b;
            return View("Index", vm);
        }
        TempData["Message"] = $"Brand \"{b.NameEn}\" created and Active.";
        return RedirectToAction(nameof(Index));
    }

    // Opens the empty item form for a brand
    public IActionResult NewItem(int brandId)
    {
        var brand = _brands.FindById(brandId);
        if (brand == null) return NotFound("Brand not found.");
        if (brand.Status == EntityStatus.Archived)
        {
            TempData["Error"] = "This brand is archived. Items cannot be added.";
            return RedirectToAction(nameof(Index));
        }
        return View("ItemForm", new ItemFormViewModel
        {
            Brand = brand, IsNew = true, Item = new MenuItem { BrandId = brandId, IsAvailable = true }
        });
    }

    // createMenuItem(brandId, nameVi, nameEn, price, isAvailable)
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CreateMenuItem(int brandId, string? nameVi, string? nameEn, string? price, bool isAvailable)
    {
        var brand = _brands.FindById(brandId);
        if (brand == null) return NotFound("Brand not found.");
        if (brand.Status == EntityStatus.Archived)
        {
            TempData["Error"] = "This brand is archived. Items cannot be added.";
            return RedirectToAction(nameof(Index));
        }
        var item = new MenuItem
        {
            BrandId = brandId,
            NameVi = (nameVi ?? "").Trim(),
            NameEn = (nameEn ?? "").Trim(),
            IsAvailable = isAvailable
        };
        bool parsed = TryParsePrice(price, out var p);
        item.Price = parsed ? p : 0;
        var errors = item.Validate();
        if (!parsed) { errors.RemoveAll(e => e.StartsWith("Price")); errors.Add("Price must be a number."); }
        if (errors.Count == 0 && _items.ExistsName(brandId, item.NameEn))
            errors.Add("This brand already has an item with this English name.");
        if (errors.Count == 0)
        {
            try { _items.Insert(item); }
            catch (SqlException ex) when (IsDuplicate(ex)) { errors.Add("This brand already has an item with this English name."); }
        }
        if (errors.Count > 0)
            return View("ItemForm", new ItemFormViewModel { Brand = brand, Item = item, IsNew = true, PriceText = price ?? "", Errors = errors });

        TempData["Message"] = $"Item \"{item.NameEn}\" created in {brand.NameEn} and Active.";
        return RedirectToAction(nameof(Index));
    }

    // Opens the form with the current values of an item
    public IActionResult EditItem(int itemId)
    {
        var item = _items.FindById(itemId);
        if (item == null) return NotFound("Item not found.");
        if (item.Status == EntityStatus.Archived)
        {
            TempData["Error"] = "An archived item is read-only.";
            return RedirectToAction(nameof(Index));
        }
        var brand = _brands.FindById(item.BrandId)!;
        return View("ItemForm", new ItemFormViewModel { Brand = brand, Item = item, PriceText = item.Price.ToString("0") });
    }

    // updateMenuItem(itemId, nameVi, nameEn, price)
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult UpdateMenuItem(int itemId, string? nameVi, string? nameEn, string? price)
    {
        var item = _items.FindById(itemId);
        if (item == null) return NotFound("Item not found.");
        if (item.Status == EntityStatus.Archived)
        {
            TempData["Error"] = "An archived item is read-only.";
            return RedirectToAction(nameof(Index));
        }
        var brand = _brands.FindById(item.BrandId)!;
        string oldNameEn = item.NameEn;
        bool parsed = TryParsePrice(price, out var p);
        item.Update((nameVi ?? "").Trim(), (nameEn ?? "").Trim(), parsed ? p : 0);
        var errors = item.Validate();
        if (!parsed) { errors.RemoveAll(e => e.StartsWith("Price")); errors.Add("Price must be a number."); }
        bool nameChanged = !string.Equals(oldNameEn, item.NameEn, StringComparison.OrdinalIgnoreCase);
        if (errors.Count == 0 && nameChanged && _items.ExistsName(item.BrandId, item.NameEn))
            errors.Add("This brand already has an item with this English name.");
        if (errors.Count == 0)
        {
            try { _items.Update(item); }
            catch (SqlException ex) when (IsDuplicate(ex)) { errors.Add("This brand already has an item with this English name."); }
        }
        if (errors.Count > 0)
            return View("ItemForm", new ItemFormViewModel { Brand = brand, Item = item, PriceText = price ?? "", Errors = errors });

        TempData["Message"] = $"Item \"{item.NameEn}\" updated.";
        return RedirectToAction(nameof(Index));
    }

    // setAvailability(itemId, isAvailable)
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult SetAvailability(int itemId, bool isAvailable)
    {
        var item = _items.FindById(itemId);
        if (item == null) return NotFound("Item not found.");
        if (item.Status == EntityStatus.Archived)
        {
            TempData["Error"] = "An archived item is read-only.";
            return RedirectToAction(nameof(Index));
        }
        item.SetAvailable(isAvailable);
        _items.Update(item);
        TempData["Message"] = $"Item \"{item.NameEn}\" is now {(isAvailable ? "available" : "unavailable")}.";
        return RedirectToAction(nameof(Index));
    }

    // archive(kind, id): asks for confirmation first (flow step 6)
    public IActionResult Archive(string kind, int id)
    {
        if (kind == "brand")
        {
            var b = _brands.FindById(id);
            if (b == null) return NotFound("Brand not found.");
            if (b.Status == EntityStatus.Archived) { TempData["Error"] = "This brand is already archived."; return RedirectToAction(nameof(Index)); }
            int active = _items.FindByBrand(id).Count(i => i.Status == EntityStatus.Active);
            return View("ConfirmArchive", new ConfirmArchiveViewModel { Kind = "brand", Id = id, Name = b.NameEn, ActiveItems = active });
        }
        if (kind == "item")
        {
            var m = _items.FindById(id);
            if (m == null) return NotFound("Item not found.");
            if (m.Status == EntityStatus.Archived) { TempData["Error"] = "This item is already archived."; return RedirectToAction(nameof(Index)); }
            return View("ConfirmArchive", new ConfirmArchiveViewModel { Kind = "item", Id = id, Name = m.NameEn });
        }
        return NotFound("Unknown kind.");
    }

    // confirmArchive(kind, id): the admin confirmed. Cancelling (exception 6a) is just the Back link, nothing changes.
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult ConfirmArchive(string kind, int id)
    {
        if (kind == "brand")
        {
            var b = _brands.FindById(id);
            if (b == null) return NotFound("Brand not found.");
            b.Items = _items.FindByBrand(id);
            int count = b.Items.Count(i => i.Status == EntityStatus.Active);
            b.Archive();
            _brands.Update(b);
            TempData["Message"] = $"Brand \"{b.NameEn}\" archived together with {count} active item(s).";
        }
        else if (kind == "item")
        {
            var m = _items.FindById(id);
            if (m == null) return NotFound("Item not found.");
            m.Archive();
            _items.Update(m);
            TempData["Message"] = $"Item \"{m.NameEn}\" archived. It stays linked to past orders.";
        }
        else return NotFound("Unknown kind.");
        return RedirectToAction(nameof(Index));
    }
}
