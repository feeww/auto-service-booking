using System.ComponentModel.DataAnnotations;
using AutoServiceBooking.Web.Models;

namespace AutoServiceBooking.Web.ViewModels
{
    public class MaterialStockFormViewModel
    {
        public Guid RequestId { get; set; }

        [Display(Name = "Матеріал")]
        [Range(1, int.MaxValue, ErrorMessage = "Оберіть матеріал.")]
        public int MaterialId { get; set; }

        [Display(Name = "Операція")]
        public MaterialStockEntryType Type { get; set; }

        [Display(Name = "Кількість")]
        [Required(ErrorMessage = "Вкажіть кількість.")]
        [StringLength(30, ErrorMessage = "Вкажіть кількість числом.")]
        public string Quantity { get; set; } = string.Empty;

        [Display(Name = "Примітка")]
        [StringLength(250, ErrorMessage = "Примітка може містити максимум 250 символів.")]
        public string? Note { get; set; }
    }
}
