namespace ProfEstate.Models.PaymentViewModel
{
    public class PaymentsViewModel
    {
        public int Id { get; set; }
        public decimal AmountPaid { get; set; }
        public DateTime TransactionDate { get; set; }
        public string Status { get; set; }
        public string PaymentMethod { get; set; }
        public string? Notes { get; internal set; }
        public decimal DeductionAmount { get; set; }
        public string DeductionReason { get; set; }
        public string ReceiptImageUrl { get; internal set; }
    }
}
