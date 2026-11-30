using System.Globalization;

namespace AutoServiceBooking.Web.Validation
{
    public static class MaterialQuantity
    {
        public const decimal Maximum = 9999999.99m;

        public static decimal Increment(string unit) => unit == "шт." ? 1m : 0.01m;

        public static string Step(string unit) => Increment(unit).ToString(CultureInfo.InvariantCulture);

        public static bool IsValid(decimal quantity, string unit)
        {
            return quantity >= 0 && quantity <= Maximum && quantity % Increment(unit) == 0;
        }

        public static bool TryParse(string value, out decimal quantity)
        {
            return decimal.TryParse(
                value.Trim().Replace(',', '.'),
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out quantity);
        }
    }
}
