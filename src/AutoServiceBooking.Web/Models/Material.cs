namespace AutoServiceBooking.Web.Models
{
    public class Material
    {
        protected Material()
        {
        }

        public Material(MaterialCategory materialCategory, string name, string unit)
        {
            ArgumentNullException.ThrowIfNull(materialCategory);

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Назва матеріалу обов'язкова.", nameof(name));
            }

            if (string.IsNullOrWhiteSpace(unit))
            {
                throw new ArgumentException("Вкажіть одиницю вимірювання.", nameof(unit));
            }

            MaterialCategory = materialCategory;
            Name = name.Trim();
            Unit = unit.Trim();
        }

        public int Id { get; private set; }

        public int MaterialCategoryId { get; private set; }

        public MaterialCategory MaterialCategory { get; private set; } = null!;

        public string Name { get; private set; } = string.Empty;

        public string Unit { get; private set; } = string.Empty;

        public bool IsDeleted { get; private set; }

        public void MarkDeleted()
        {
            IsDeleted = true;
        }
    }
}
