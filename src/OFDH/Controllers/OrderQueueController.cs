using Microsoft.AspNetCore.Mvc;
using OFDH.DataAccess;
using OFDH.Domain;
using OFDH.Models;

namespace OFDH.Controllers;

// UC2 Confirm or reject an incoming order - author 524V0004
// Kitchen staff are assumed signed in; the hub in the address stands for their hub (A-17).
public class OrderQueueController : Controller
{
    private readonly OrderDA _orders;
    private readonly HubDA _hubs;
    private readonly PaymentDA _payments;
    private readonly IPaymentGateway _gateway;

    public OrderQueueController(OrderDA orders, HubDA hubs, PaymentDA payments, IPaymentGateway gateway)
    {
        _orders = orders; _hubs = hubs; _payments = payments; _gateway = gateway;
    }

    // openQueue(hubId)
    public IActionResult Index(int hubId = 1)
    {
        var hub = _hubs.FindById(hubId);
        if (hub == null) return NotFound("Hub not found.");
        var vm = new QueueViewModel
        {
            Hub = hub,
            AllHubs = _hubs.FindAll(),
            Orders = _orders.FindPlacedByHub(hubId),
            Load = _hubs.CountActiveOrders(hubId)
        };
        return View(vm);
    }

    // selectOrder(orderId)
    public IActionResult Details(int hubId, int orderId)
    {
        var hub = _hubs.FindById(hubId);
        if (hub == null) return NotFound("Hub not found.");
        var order = _orders.FindById(orderId);
        if (order == null || order.HubId != hubId)
        {
            TempData["Error"] = "Order not found for this hub.";
            return RedirectToAction(nameof(Index), new { hubId });
        }
        if (order.Status != OrderStatus.Placed)   // exception 3a
        {
            TempData["Error"] = $"Order #{orderId} is no longer Placed (status {order.Status}). The list was refreshed.";
            return RedirectToAction(nameof(Index), new { hubId });
        }
        return View(new OrderDetailsViewModel { Hub = hub, Order = order, Load = _hubs.CountActiveOrders(hubId) });
    }

    // confirmOrder(orderId)
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Confirm(int hubId, int orderId)
    {
        var hub = _hubs.FindById(hubId);
        var order = _orders.FindById(orderId);
        if (hub == null || order == null || order.HubId != hubId)
        {
            TempData["Error"] = "Order not found for this hub.";
            return RedirectToAction(nameof(Index), new { hubId });
        }
        if (order.Status != OrderStatus.Placed)   // exception 3a
        {
            TempData["Error"] = $"Order #{orderId} is no longer Placed (status {order.Status}). The list was refreshed.";
            return RedirectToAction(nameof(Index), new { hubId });
        }

        int active = _hubs.CountActiveOrders(hubId);
        if (!hub.HasCapacity(active))             // exception 5a, include "Check hub capacity"
        {
            TempData["Error"] = $"Hub at capacity ({active} of {hub.Capacity}). Confirm is blocked; you can only reject this order.";
            return RedirectToAction(nameof(Details), new { hubId, orderId });
        }

        order.Confirm(DateTime.Now);
        if (!_orders.Update(order))
        {
            TempData["Error"] = "The order changed or the hub reached capacity just now. Nothing was confirmed.";
            return RedirectToAction(nameof(Index), new { hubId });
        }
        TempData["Message"] = $"Order #{orderId} confirmed. Hub load is now {active + 1} of {hub.Capacity}.";
        return RedirectToAction(nameof(Index), new { hubId });
    }

    // rejectOrder(orderId, reason, note)
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Reject(int hubId, int orderId, string? reason, string? note)
    {
        var order = _orders.FindById(orderId);
        if (order == null || order.HubId != hubId)
        {
            TempData["Error"] = "Order not found for this hub.";
            return RedirectToAction(nameof(Index), new { hubId });
        }
        if (order.Status != OrderStatus.Placed)   // exception 3a
        {
            TempData["Error"] = $"Order #{orderId} is no longer Placed (status {order.Status}). The list was refreshed.";
            return RedirectToAction(nameof(Index), new { hubId });
        }
        if (!Enum.TryParse<RejectReason>(reason, out var parsed))   // exception 4c
        {
            TempData["Error"] = "Please choose a reject reason.";
            return RedirectToAction(nameof(Details), new { hubId, orderId });
        }

        order.Reject(parsed, note);
        if (!_orders.Update(order))
        {
            TempData["Error"] = "The order changed just now. Nothing was rejected.";
            return RedirectToAction(nameof(Index), new { hubId });
        }

        string refundText = "";
        var payment = _payments.FindByOrder(orderId);
        if (payment != null && payment.IsPaidOnline())   // extend "Refund online payment"
        {
            if (_gateway.Refund(payment.PaymentId, payment.Amount))
            {
                payment.MarkRefunded();
                refundText = " The online payment was refunded.";
            }
            else
            {
                payment.MarkRefundPending();   // exception 4b
                refundText = " The refund failed and is marked RefundPending for office staff.";
            }
            _payments.Update(payment);
        }
        TempData["Message"] = $"Order #{orderId} rejected ({parsed}).{refundText}";
        return RedirectToAction(nameof(Index), new { hubId });
    }
}
