namespace AutoServiceBooking.Web.Models
{
    public class MaterialCategory
    {
        protected MaterialCategory()
        {
        }

        public MaterialCategory(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Назва категорії обов'язкова.", nameof(name));
            }

            Name = name.Trim();
        }

        public int Id { get; private set; }

        public string Name { get; private set; } = string.Empty;
    }
}
