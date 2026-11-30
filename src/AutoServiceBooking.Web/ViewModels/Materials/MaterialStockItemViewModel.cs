using AutoServiceBooking.Web.Validation;

namespace AutoServiceBooking.Web.ViewModels
{
    public class MaterialStockItemViewModel
    {
        public int Id { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Unit { get; set; } = string.Empty;

        public decimal Received { get; set; }

        public decimal Adjusted { get; set; }

        public decimal Used { get; set; }

        public decimal Balance => Received + Adjusted - Used;

        public decimal AvailableQuantity
        {
            get
            {
                decimal increment = MaterialQuantity.Increment(Unit);
                decimal quantity = Math.Clamp(Balance, 0, MaterialQuantity.Maximum);
                return decimal.Floor(quantity / increment) * increment;
            }
        }
    }
}
