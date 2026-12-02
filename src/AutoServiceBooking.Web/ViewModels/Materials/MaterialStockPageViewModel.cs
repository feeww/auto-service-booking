namespace AutoServiceBooking.Web.ViewModels
{
    public class MaterialStockPageViewModel
    {
        public MaterialStockFormViewModel Form { get; set; } = new();

        public List<MaterialStockItemViewModel> Materials { get; set; } = new();

        public List<MaterialFilterOptionViewModel> HistoryMaterials { get; set; } = new();

        public List<MaterialMovementViewModel> Movements { get; set; } = new();

        public int? MaterialId { get; set; }

        public string? Kind { get; set; }

        public int Page { get; set; } = 1;

        public int TotalPages { get; set; }
    }
}
