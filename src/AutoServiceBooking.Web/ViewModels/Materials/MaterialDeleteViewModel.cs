namespace AutoServiceBooking.Web.ViewModels
{
    public class MaterialDeleteViewModel
    {
        public int Id { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Unit { get; set; } = string.Empty;

        public decimal Received { get; set; }

        public decimal Adjusted { get; set; }

        public decimal Used { get; set; }

        public decimal Balance => Received + Adjusted - Used;

        public int StockEntriesCount { get; set; }

        public int BookingMaterialsCount { get; set; }

        public bool HasHistory => StockEntriesCount > 0 || BookingMaterialsCount > 0;
    }
}
