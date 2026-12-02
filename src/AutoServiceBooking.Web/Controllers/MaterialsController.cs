using AutoServiceBooking.Web.Data;
using AutoServiceBooking.Web.Extensions;
using AutoServiceBooking.Web.Models;
using AutoServiceBooking.Web.Services.Materials;
using AutoServiceBooking.Web.Validation;
using AutoServiceBooking.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AutoServiceBooking.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MaterialsController : Controller
    {
        private readonly MaterialInventoryService _inventoryService;
        private readonly ApplicationDbContext _dbContext;

        public MaterialsController(MaterialInventoryService inventoryService, ApplicationDbContext dbContext)
        {
            _inventoryService = inventoryService;
            _dbContext = dbContext;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? materialId, string? kind, int page = 1)
        {
            MaterialStockFormViewModel form = new()
            {
                RequestId = Guid.NewGuid(),
                MaterialId = materialId ?? 0
            };

            return View(await _inventoryService.GetPageAsync(materialId, kind, page, form));
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            return View(await FillCategoryOptionsAsync(new MaterialFormViewModel()));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MaterialFormViewModel form)
        {
            if (form.Unit is not ("шт." or "л" or "кг" or "м"))
            {
                ModelState.AddModelError(nameof(form.Unit), "Оберіть одиницю зі списку.");
            }

            if (form.CategoryId == 0 && string.IsNullOrWhiteSpace(form.NewCategoryName))
            {
                ModelState.AddModelError(nameof(form.NewCategoryName), "Вкажіть назву нової категорії.");
            }

            if (!ModelState.IsValid)
            {
                return View(await FillCategoryOptionsAsync(form));
            }

            MaterialCategory? category;
            if (form.CategoryId == 0)
            {
                string categoryName = form.NewCategoryName!.Trim();
                string categoryNameLower = categoryName.ToLowerInvariant();
                category = await _dbContext.MaterialCategories.FirstOrDefaultAsync(
                    item => item.Name.ToLower() == categoryNameLower)
                    ?? new MaterialCategory(categoryName);
            }
            else
            {
                category = await _dbContext.MaterialCategories.FindAsync(form.CategoryId!.Value);
            }

            if (category == null)
            {
                ModelState.AddModelError(nameof(form.CategoryId), "Категорію не знайдено. Оберіть її зі списку.");
                return View(await FillCategoryOptionsAsync(form));
            }

            string materialName = form.Name.Trim();
            string materialNameLower = materialName.ToLowerInvariant();
            if (category.Id != 0 && await _dbContext.Materials.AnyAsync(
                material => !material.IsDeleted &&
                    material.MaterialCategoryId == category.Id &&
                    material.Name.ToLower() == materialNameLower))
            {
                ModelState.AddModelError(nameof(form.Name), "У цій категорії вже є матеріал із такою назвою.");
                return View(await FillCategoryOptionsAsync(form));
            }

            Material newMaterial = new(category, materialName, form.Unit);
            _dbContext.Materials.Add(newMaterial);

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Materials_MaterialCategoryId_Name" or "IX_MaterialCategories_Name" })
            {
                ModelState.AddModelError(string.Empty, "Матеріал або категорію вже додано. Перевірте назву й категорію.");
                return View(await FillCategoryOptionsAsync(form));
            }

            TempData["SuccessMessage"] = "Матеріал додано. Вкажіть надходження або фактичний залишок.";
            return RedirectToAction(nameof(Index), new { materialId = newMaterial.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save([Bind(Prefix = "Form")] MaterialStockFormViewModel form)
        {
            if (form.RequestId == Guid.Empty)
            {
                return BadRequest();
            }

            if (!Enum.IsDefined(form.Type))
            {
                ModelState.AddModelError("Form.Type", "Оберіть операцію.");
            }

            if (form.Type == MaterialStockEntryType.Adjustment && string.IsNullOrWhiteSpace(form.Note))
            {
                ModelState.AddModelError("Form.Note", "Вкажіть причину коригування.");
            }

            if (!MaterialQuantity.TryParse(form.Quantity ?? string.Empty, out decimal quantity))
            {
                ModelState.AddModelError("Form.Quantity", "Вкажіть кількість числом.");
            }

            if (ModelState.IsValid)
            {
                var (error, alreadyRecorded) = await _inventoryService.RecordAsync(form, quantity, User.GetUserId());

                if (error == null)
                {
                    if (alreadyRecorded)
                    {
                        TempData["SuccessMessage"] = "Цю операцію вже збережено.";
                    }
                    else
                    {
                        TempData["SuccessMessage"] = form.Type == MaterialStockEntryType.Receipt
                            ? "Надходження збережено."
                            : "Фактичний залишок збережено.";
                    }
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, error);
            }

            return View(nameof(Index), await _inventoryService.GetPageAsync(null, null, 1, form));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            MaterialDeleteViewModel? model = await _inventoryService.GetDeleteInfoAsync(id);
            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            (bool notFound, string? materialName) = await _inventoryService.DeleteAsync(id);

            if (notFound)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = $"Матеріал «{materialName}» видалено зі складу.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<MaterialFormViewModel> FillCategoryOptionsAsync(MaterialFormViewModel form)
        {
            form.CategoryOptions = await _dbContext.MaterialCategories
                .OrderBy(category => category.Name)
                .Select(category => new SelectListItem
                {
                    Value = category.Id.ToString(),
                    Text = category.Name
                })
                .ToListAsync();

            return form;
        }
    }
}
