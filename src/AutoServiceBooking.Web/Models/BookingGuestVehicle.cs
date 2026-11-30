namespace AutoServiceBooking.Web.Models
{
    public class BookingGuestVehicle
    {
        protected BookingGuestVehicle()
        {
        }

        public BookingGuestVehicle(string make, string model, int year, string licensePlate, int mileage, VehicleFuelType fuelType)
        {
            if (string.IsNullOrWhiteSpace(make))
            {
                throw new ArgumentException("Марка автомобіля обов'язкова.", nameof(make));
            }

            if (string.IsNullOrWhiteSpace(model))
            {
                throw new ArgumentException("Модель автомобіля обов'язкова.", nameof(model));
            }

            if (year < 1900 || year > DateTime.UtcNow.Year + 1)
            {
                throw new ArgumentException("Рік випуску автомобіля некоректний.", nameof(year));
            }

            if (string.IsNullOrWhiteSpace(licensePlate))
            {
                throw new ArgumentException("Номерний знак обов'язковий.", nameof(licensePlate));
            }

            if (mileage < 0)
            {
                throw new ArgumentException("Пробіг не може бути від'ємним.", nameof(mileage));
            }

            Make = make.Trim();
            Model = model.Trim();
            Year = year;
            LicensePlate = licensePlate.Trim().ToUpperInvariant();
            Mileage = mileage;
            FuelType = fuelType;
        }

        public int BookingId { get; private set; }

        public string Make { get; private set; } = string.Empty;

        public string Model { get; private set; } = string.Empty;

        public int Year { get; private set; }

        public string LicensePlate { get; private set; } = string.Empty;

        public int Mileage { get; private set; }

        public VehicleFuelType FuelType { get; private set; }
    }
}
