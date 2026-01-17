namespace ProfEstate.Models.PaymentViewModel
{
    public class UploadReceiptViewModel
    {
        public int ContractId { get; set; }
        public decimal MonthlyRent { get; set; }
        public decimal Amount { get; set; }
        public IFormFile ReceiptFile { get; set; }
    }
}
