using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using OFDH.DataAccess;
using OFDH.Domain;
using OFDH.Models;

namespace OFDH.Controllers;

// UC1 Place an order - author 524V0004 (final design class diagram, Figure 21)
// The customer is assumed signed in (A-17); the draft order is kept in the session between screens.
public class PlaceOrderController : Controller
{
    private const string DraftKey = "draft";
    private readonly HubDA _hubs;
    private readonly MenuItemDA _items;
    private readonly VoucherDA _vouchers;
    private readonly OrderDA _orders;
    private readonly CustomerDA _customers;
    private readonly SettingDA _settings;
    private readonly IPaymentGateway _gateway;

    public PlaceOrderController(HubDA hubs, MenuItemDA items, VoucherDA vouchers, OrderDA orders,
                                CustomerDA customers, SettingDA settings, IPaymentGateway gateway)
    {
        _hubs = hubs; _items = items; _vouchers = vouchers; _orders = orders;
        _customers = customers; _settings = settings; _gateway = gateway;
    }

    // ----- session helpers -----
    private OrderDraft? LoadDraft()
    {
        var s = HttpContext.Session.GetString(DraftKey);
        return s == null ? null : JsonSerializer.Deserialize<OrderDraft>(s);
    }
    private void SaveDraft(OrderDraft d) => HttpContext.Session.SetString(DraftKey, JsonSerializer.Serialize(d));

    private static bool TryParseNumber(string? s, out double value) =>
        double.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    private List<HubOption> OfferedHubs(DeliveryAddress address, out int busyCount)
    {
        var policy = _settings.LoadPricingPolicy();
        var inRange = _hubs.FindInRange(address, policy.MaxDeliveryKm);
        busyCount = inRange.Count(h => h.IsBusy(h.ActiveOrders));
        return inRange
            .Where(h => !h.IsBusy(h.ActiveOrders))                       // FR1: busy hubs are not offered
            .Select(h => new HubOption
            {
                Hub = h,
                DistanceKm = Math.Round(h.DistanceTo(address), 2),
                Quiet = h.ActiveOrders * 2 < h.Capacity
            })
            .OrderByDescending(o => o.Quiet)
            .ThenBy(o => (double)o.Hub.ActiveOrders / o.Hub.Capacity)
            .ThenBy(o => o.DistanceKm)
            .ToList();
    }

    // ----- step 1: delivery address (flow 1) -----
    public IActionResult Index()
    {
        return View(new AddressFormViewModel { Customers = _customers.FindAll(), CustomerId = 1 });
    }

    // enterAddress(address)  (flow 1 and 2, exception 2a)
    [HttpPost]
    public IActionResult Address(int customerId, string addressType, string street, string district, string latitude, string longitude)
    {
        var vm = new AddressFormViewModel
        {
            Customers = _customers.FindAll(), CustomerId = customerId, AddressType = addressType,
            Street = street ?? "", District = district ?? "", Latitude = latitude ?? "", Longitude = longitude ?? ""
        };
        var customer = _customers.FindById(customerId);
        if (customer == null) vm.Errors.Add("Please choose a customer.");
        if (!Enum.TryParse<AddressType>(addressType, out var type)) vm.Errors.Add("Please choose an address type.");
        if (string.IsNullOrWhiteSpace(street)) vm.Errors.Add("Street is required.");
        if (string.IsNullOrWhiteSpace(district)) vm.Errors.Add("District is required.");
        if (!TryParseNumber(latitude, out var lat) || lat < -90 || lat > 90) vm.Errors.Add("Latitude must be a number between -90 and 90.");
        if (!TryParseNumber(longitude, out var lon) || lon < -180 || lon > 180) vm.Errors.Add("Longitude must be a number between -180 and 180.");
        if (vm.Errors.Count > 0) return View("Index", vm);

        var address = new DeliveryAddress { Type = type, Street = street!.Trim(), District = district!.Trim(), Latitude = lat, Longitude = lon };
        var policy = _settings.LoadPricingPolicy();
        if (_hubs.FindInRange(address, policy.MaxDeliveryKm).Count == 0)
        {
            vm.Errors.Add($"No hub delivers to this address (maximum {policy.MaxDeliveryKm:0.#} km from a hub).");   // 2a
            return View("Index", vm);
        }

        SaveDraft(new OrderDraft
        {
            Order = new Order { CustomerId = customer!.CustomerId, Address = address },
            CustomerName = customer.Name,
            CustomerType = customer.Type
        });
        return RedirectToAction("Hubs");
    }

    // ----- step 2: choose a hub (flow 2 and 3) -----
    public IActionResult Hubs()
    {
        var draft = LoadDraft();
        if (draft?.Order.Address == null) return RedirectToAction("Index");
        var options = OfferedHubs(draft.Order.Address, out var busy);
        return View(new HubsViewModel { Draft = draft, Options = options, BusyCount = busy });
    }

    // selectHub(hubId)
    [HttpPost]
    public IActionResult SelectHub(int hubId)
    {
        var draft = LoadDraft();
        if (draft?.Order.Address == null) return RedirectToAction("Index");
        var option = OfferedHubs(draft.Order.Address, out _).FirstOrDefault(o => o.Hub.HubId == hubId);
        if (option == null)
        {
            TempData["Error"] = "That hub is not available for this address any more. Please choose another hub.";
            return RedirectToAction("Hubs");
        }
        draft.Order.HubId = option.Hub.HubId;
        draft.Order.HubName = option.Hub.Name;
        draft.Order.DistanceKm = option.DistanceKm;
        draft.Order.Lines.Clear();
        draft.Order.ApplyVoucher(null);
        SaveDraft(draft);
        return RedirectToAction("Menu");
    }

    // ----- step 3: items (flow 4 and 5) -----
    public IActionResult Menu()
    {
        var draft = LoadDraft();
        if (draft == null || draft.Order.HubId == 0) return RedirectToAction("Index");
        return View(new MenuViewModel { Draft = draft, Items = _items.FindAvailableByHub(draft.Order.HubId) });
    }

    // addItem(itemId, quantity) for all items of the form at once
    [HttpPost]
    public IActionResult AddItems(Dictionary<int, int>? qty)
    {
        var draft = LoadDraft();
        if (draft == null || draft.Order.HubId == 0) return RedirectToAction("Index");
        qty ??= new Dictionary<int, int>();
        var available = _items.FindAvailableByHub(draft.Order.HubId);

        draft.Order.Lines.Clear();
        foreach (var pair in qty.Where(p => p.Value > 0))
        {
            var item = available.FirstOrDefault(i => i.ItemId == pair.Key);
            if (item == null) continue;                          // not offered by this hub
            draft.Order.AddLine(item, Math.Min(pair.Value, 50));
        }
        if (draft.Order.Lines.Count == 0)
        {
            TempData["Error"] = "Please add at least one item.";
            return RedirectToAction("Menu");
        }
        SaveDraft(draft);
        return RedirectToAction("Summary");
    }

    // ----- step 4: voucher, payment and price summary (flow 6, 7, 8) -----
    public IActionResult Summary()
    {
        var draft = LoadDraft();
        if (draft == null || draft.Order.Lines.Count == 0) return RedirectToAction("Index");
        Reprice(draft);
        SaveDraft(draft);
        return View(new SummaryViewModel { Draft = draft, Methods = AllowedMethods(draft) });
    }

    private static List<PaymentMethod> AllowedMethods(OrderDraft d) =>
        new Customer { Type = d.CustomerType }.AllowedMethods();

    // Recalculates all amounts; a voucher that no longer fits (smaller order) is dropped with a reason.
    private void Reprice(OrderDraft draft)
    {
        var order = draft.Order;
        if (order.Voucher != null)
        {
            var subtotal = order.Lines.Sum(l => l.LineTotal());
            var problem = order.Voucher.CheckValid(subtotal, DateOnly.FromDateTime(DateTime.Today));
            if (problem != null) { TempData["Error"] = problem; order.ApplyVoucher(null); }
        }
        order.CalculateTotal(_settings.LoadPricingPolicy(), DateTime.Now);
    }

    // applyVoucher(code) and selectPayment(method); the price is shown again (exception 6a)
    [HttpPost]
    public IActionResult UpdatePrice(string? voucherCode, PaymentMethod method)
    {
        var draft = LoadDraft();
        if (draft == null || draft.Order.Lines.Count == 0) return RedirectToAction("Index");

        if (!AllowedMethods(draft).Contains(method))
        {
            TempData["Error"] = "That payment method is not offered for this customer type.";
            return RedirectToAction("Summary");
        }
        draft.Method = method;

        var code = (voucherCode ?? "").Trim().ToUpperInvariant();
        if (code.Length == 0)
        {
            draft.Order.ApplyVoucher(null);
        }
        else
        {
            var voucher = _vouchers.FindByCode(code);
            var subtotal = draft.Order.Lines.Sum(l => l.LineTotal());
            string? problem = voucher == null
                ? $"Voucher {code} does not exist."
                : voucher.CheckValid(subtotal, DateOnly.FromDateTime(DateTime.Today));
            if (problem != null) { TempData["Error"] = problem; draft.Order.ApplyVoucher(null); }
            else { draft.Order.ApplyVoucher(voucher); TempData["Message"] = $"Voucher {code} applied."; }
        }
        SaveDraft(draft);
        return RedirectToAction("Summary");
    }

    // ----- step 5: confirm (flow 9 to 12, exceptions 9a, 10a, 11a) -----
    [HttpPost]
    public IActionResult Confirm(decimal expectedTotal)
    {
        var draft = LoadDraft();
        if (draft == null || draft.Order.Lines.Count == 0) return RedirectToAction("Index");
        var order = draft.Order;

        // NFR3: the total saved is the total the customer saw
        if (order.Total != expectedTotal)
        {
            TempData["Error"] = "The price changed. Please check the summary again.";
            return RedirectToAction("Summary");
        }

        // flow 10: re-check hub load
        var hub = _hubs.FindById(order.HubId);
        if (hub == null || hub.IsBusy(_hubs.CountActiveOrders(order.HubId)))
        {
            TempData["Error"] = $"{order.HubName} has just become busy. Please choose another hub.";
            return RedirectToAction("Hubs");
        }

        // flow 10: re-check item availability and prices
        var available = _items.FindAvailableByHub(order.HubId);
        var missing = order.Lines.Where(l => available.All(i => i.ItemId != l.ItemId)).Select(l => l.ItemName).ToList();
        if (missing.Count > 0)
        {
            TempData["Error"] = "No longer available: " + string.Join(", ", missing) + ". Please change your items.";
            return RedirectToAction("Menu");
        }
        bool priceChanged = false;
        foreach (var line in order.Lines)
        {
            var current = available.First(i => i.ItemId == line.ItemId);
            if (current.Price != line.UnitPrice) { line.UnitPrice = current.Price; priceChanged = true; }
        }
        if (priceChanged)
        {
            order.CalculateTotal(_settings.LoadPricingPolicy(), DateTime.Now);
            SaveDraft(draft);
            TempData["Error"] = "A price has changed. Please check the new total.";
            return RedirectToAction("Summary");
        }

        // flow 11: online payment through the gateway; exception 11a: declined, nothing is saved
        if (draft.Method != PaymentMethod.Cash && !_gateway.Charge(order.Total, draft.Method))
        {
            TempData["Error"] = "The payment was declined. Choose another method or try again.";
            return RedirectToAction("Summary");
        }

        // flow 12 / post-conditions 1 to 5
        order.Payment = new Payment
        {
            Method = draft.Method,
            Status = draft.Method == PaymentMethod.Cash ? PaymentStatus.Pending : PaymentStatus.Paid,
            Amount = order.Total
        };
        order.Place(DateTime.Now);
        int orderId = _orders.Save(order);
        HttpContext.Session.Remove(DraftKey);
        return RedirectToAction("Receipt", new { id = orderId });
    }

    public IActionResult Receipt(int id)
    {
        var order = _orders.FindReceipt(id);
        if (order == null) return NotFound("Order not found.");
        return View(order);
    }
}
