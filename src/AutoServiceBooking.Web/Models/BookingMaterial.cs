using AutoServiceBooking.Web.Validation;

namespace AutoServiceBooking.Web.Models
{
    public class BookingMaterial
    {
        protected BookingMaterial()
        {
        }

        public BookingMaterial(int bookingId, Material material, decimal quantity)
        {
            if (quantity <= 0 || !MaterialQuantity.IsValid(quantity, material.Unit))
            {
                throw new ArgumentException($"Перевірте кількість для «{material.Name}». Крок: {MaterialQuantity.Step(material.Unit)} {material.Unit}.");
            }

            BookingId = bookingId;
            MaterialId = material.Id;
            Quantity = quantity;
        }

        public int BookingId { get; private set; }

        public Booking Booking { get; private set; } = null!;

        public int MaterialId { get; private set; }

        public Material Material { get; private set; } = null!;

        public decimal Quantity { get; private set; }
    }
}
