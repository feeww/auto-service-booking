namespace AutoServiceBooking.Web.ViewModels
{
    public class MaterialMovementViewModel
    {
        public Guid? EntryId { get; set; }

        public int? BookingId { get; set; }

        public int MaterialId { get; set; }

        public string MaterialName { get; set; } = string.Empty;

        public bool IsMaterialDeleted { get; set; }

        public string Unit { get; set; } = string.Empty;

        public string Kind { get; set; } = string.Empty;

        public decimal Quantity { get; set; }

        public DateTime CreatedAt { get; set; }

        public string? Note { get; set; }

        public string? AdministratorName { get; set; }
    }
}
