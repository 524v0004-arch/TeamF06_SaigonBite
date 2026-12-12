namespace OFDH.Domain;

// Names match the text stored in the database (assumption A-15).
public enum OrderStatus { Placed, Confirmed, Rejected, Preparing, Ready, OnTheWay, Delivered, Cancelled, Failed }
public enum RejectReason { TooBusy, ItemUnavailable, Other }
public enum PaymentMethod { Cash, Card, EWallet }
public enum PaymentStatus { Pending, Paid, Refunded, RefundPending }
// UC3: a brand or menu item is Active or Archived, never deleted (A-16).
public enum EntityStatus { Active, Archived }
// UC1 and UC4 - author 524V0004
public enum AddressType { Home, Office, Hotel }
public enum CustomerType { Local, Tourist }
public enum VoucherKind { Percent, Fixed }
public enum ReportType { Sales, HubWorkload, DeliveryPerformance }
