using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AutoServiceBooking.Web.ViewModels
{
    public class MaterialFormViewModel
    {
        [Display(Name = "Назва матеріалу")]
        [Required(ErrorMessage = "Вкажіть назву матеріалу.")]
        [StringLength(100, ErrorMessage = "Назва може містити до 100 символів.")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Категорія")]
        [Required(ErrorMessage = "Оберіть категорію матеріалу.")]
        public int? CategoryId { get; set; }

        [Display(Name = "Назва нової категорії")]
        [StringLength(100, ErrorMessage = "Назва категорії може містити до 100 символів.")]
        public string? NewCategoryName { get; set; }

        [Display(Name = "Одиниця вимірювання")]
        [Required(ErrorMessage = "Оберіть одиницю вимірювання.")]
        public string Unit { get; set; } = string.Empty;

        public List<SelectListItem> CategoryOptions { get; set; } = new();
    }
}
