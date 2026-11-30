using AutoServiceBooking.Web.Models.Users;

namespace AutoServiceBooking.Web.Models
{
    public class MaterialStockEntry
    {
        protected MaterialStockEntry()
        {
        }

        public MaterialStockEntry(Guid id, int materialId, int administratorId, MaterialStockEntryType type, decimal quantity, string? note)
        {
            Id = id;
            MaterialId = materialId;
            AdministratorId = administratorId;
            Type = type;
            Quantity = quantity;
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        }

        public Guid Id { get; private set; }

        public int MaterialId { get; private set; }

        public Material Material { get; private set; } = null!;

        public int AdministratorId { get; private set; }

        public AdminUser Administrator { get; private set; } = null!;

        public MaterialStockEntryType Type { get; private set; }

        public decimal Quantity { get; private set; }

        public string? Note { get; private set; }

        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    }
}
