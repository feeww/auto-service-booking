using AutoServiceBooking.Web.Models;

namespace AutoServiceBooking.Web.Extensions
{
    public static class BookingExtensions
    {
        public static string GetVehicleTitle(this Booking booking)
        {
            if (booking.Vehicle is Vehicle vehicle)
            {
                return $"{vehicle.LicensePlate} — {vehicle.Make} {vehicle.Model} ({vehicle.Year})";
            }

            if (booking.GuestVehicle is BookingGuestVehicle guestVehicle)
            {
                return $"{guestVehicle.LicensePlate} — {guestVehicle.Make} {guestVehicle.Model} ({guestVehicle.Year})";
            }

            return "Не вказано";
        }
    }
}
