namespace OFDH.Domain;

// Names match the text stored in the database (assumption A-15).
public enum OrderStatus { Placed, Confirmed, Rejected, Preparing, Ready, OnTheWay, Delivered, Cancelled, Failed }
public enum RejectReason { TooBusy, ItemUnavailable, Other }
public enum PaymentMethod { Cash, Card, EWallet }
public enum PaymentStatus { Pending, Paid, Refunded, RefundPending }
