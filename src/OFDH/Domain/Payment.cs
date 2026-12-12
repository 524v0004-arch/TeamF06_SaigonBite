namespace OFDH.Domain;

public class Payment
{
    public int PaymentId { get; set; }
    public int OrderId { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; }
    public decimal Amount { get; set; }

    public bool IsPaidOnline() => Method != PaymentMethod.Cash && Status == PaymentStatus.Paid;
    public void MarkPaid() => Status = PaymentStatus.Paid;            // UC1
    public void MarkRefunded() => Status = PaymentStatus.Refunded;    // UC2
    public void MarkRefundPending() => Status = PaymentStatus.RefundPending;
}
