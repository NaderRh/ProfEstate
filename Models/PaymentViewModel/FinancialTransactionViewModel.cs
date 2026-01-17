namespace ProfEstate.Models.PaymentViewModel
{
    public class FinancialTransactionViewModel
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public string UnitNumber { get; set; }
        public string TenantName { get; set; }
        public string ReferenceNumber { get; set; }
        public string Notes { get; set; }
    }
}
