using AutoServiceBooking.Web.Data;
using AutoServiceBooking.Web.Models;
using AutoServiceBooking.Web.Validation;
using AutoServiceBooking.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AutoServiceBooking.Web.Services.Materials
{
    public class MaterialInventoryService
    {
        private const int HistoryPageSize = 15;
        private readonly ApplicationDbContext _dbContext;

        public MaterialInventoryService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public Task<List<Material>> LockMaterialsAsync(int[] materialIds)
        {
            // Every stock writer takes these locks in the same order before reading balances.
            return _dbContext.Materials
                .FromSql($"""
                    SELECT * FROM "Materials" WHERE "Id" = ANY ({materialIds}) AND NOT "IsDeleted" ORDER BY "Id" FOR UPDATE
                    """)
                .AsNoTracking()
                .ToListAsync();
        }

        public Task<List<MaterialStockItemViewModel>> GetStockAsync(int[]? materialIds = null)
        {
            IQueryable<Material> materials = _dbContext.Materials.Where(material => !material.IsDeleted);

            if (materialIds != null)
            {
                materials = materials.Where(material => materialIds.Contains(material.Id));
            }

            return materials
                .OrderBy(material => material.MaterialCategory.Name)
                .ThenBy(material => material.Name)
                .Select(material => new MaterialStockItemViewModel
                {
                    Id = material.Id,
                    CategoryName = material.MaterialCategory.Name,
                    Name = material.Name,
                    Unit = material.Unit,
                    Received = _dbContext.MaterialStockEntries
                        .Where(entry => entry.MaterialId == material.Id && entry.Type == MaterialStockEntryType.Receipt)
                        .Sum(entry => (decimal?)entry.Quantity) ?? 0,
                    Adjusted = _dbContext.MaterialStockEntries
                        .Where(entry => entry.MaterialId == material.Id && entry.Type == MaterialStockEntryType.Adjustment)
                        .Sum(entry => (decimal?)entry.Quantity) ?? 0,
                    Used = _dbContext.BookingMaterials
                        .Where(bookingMaterial => bookingMaterial.MaterialId == material.Id)
                        .Sum(bookingMaterial => (decimal?)bookingMaterial.Quantity) ?? 0
                })
                .ToListAsync();
        }

        public Task<MaterialDeleteViewModel?> GetDeleteInfoAsync(int id)
        {
            return _dbContext.Materials
                .Where(material => material.Id == id && !material.IsDeleted)
                .Select(material => new MaterialDeleteViewModel
                {
                    Id = material.Id,
                    CategoryName = material.MaterialCategory.Name,
                    Name = material.Name,
                    Unit = material.Unit,
                    Received = _dbContext.MaterialStockEntries
                        .Where(entry => entry.MaterialId == material.Id && entry.Type == MaterialStockEntryType.Receipt)
                        .Sum(entry => (decimal?)entry.Quantity) ?? 0,
                    Adjusted = _dbContext.MaterialStockEntries
                        .Where(entry => entry.MaterialId == material.Id && entry.Type == MaterialStockEntryType.Adjustment)
                        .Sum(entry => (decimal?)entry.Quantity) ?? 0,
                    Used = _dbContext.BookingMaterials
                        .Where(bookingMaterial => bookingMaterial.MaterialId == material.Id)
                        .Sum(bookingMaterial => (decimal?)bookingMaterial.Quantity) ?? 0,
                    StockEntriesCount = _dbContext.MaterialStockEntries
                        .Count(entry => entry.MaterialId == material.Id),
                    BookingMaterialsCount = _dbContext.BookingMaterials
                        .Count(bookingMaterial => bookingMaterial.MaterialId == material.Id)
                })
                .SingleOrDefaultAsync();
        }

        public async Task<(bool NotFound, string? MaterialName)> DeleteAsync(int id)
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            Material? material = await _dbContext.Materials
                .FromSql($"""
                    SELECT * FROM "Materials" WHERE "Id" = {id} AND NOT "IsDeleted" FOR UPDATE
                    """)
                .SingleOrDefaultAsync();

            if (material == null)
            {
                return (true, null);
            }

            string materialName = material.Name;
            bool hasHistory = await _dbContext.MaterialStockEntries.AnyAsync(entry => entry.MaterialId == id)
                || await _dbContext.BookingMaterials.AnyAsync(bookingMaterial => bookingMaterial.MaterialId == id);

            if (hasHistory)
            {
                material.MarkDeleted();
            }
            else
            {
                _dbContext.Materials.Remove(material);
            }

            await _dbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return (false, materialName);
        }

        public async Task<(string? Error, bool AlreadyRecorded)> RecordAsync(
            MaterialStockFormViewModel form, decimal quantity, int administratorId)
        {
            int[] materialIds = [form.MaterialId];
            await using var transaction = await _dbContext.Database.BeginTransactionAsync();
            Material? material = (await LockMaterialsAsync(materialIds)).SingleOrDefault();

            if (material == null)
            {
                return ("Матеріал не знайдено.", false);
            }

            if (!MaterialQuantity.IsValid(quantity, material.Unit) ||
                (form.Type == MaterialStockEntryType.Receipt && quantity == 0))
            {
                return ($"Перевірте кількість для «{material.Name}». Крок: {MaterialQuantity.Step(material.Unit)} {material.Unit}.", false);
            }

            MaterialStockEntry? existingEntry = await _dbContext.MaterialStockEntries
                .AsNoTracking()
                .SingleOrDefaultAsync(entry => entry.Id == form.RequestId);

            if (existingEntry != null)
            {
                return existingEntry.MaterialId == material.Id && existingEntry.AdministratorId == administratorId &&
                    existingEntry.Type == form.Type &&
                    (form.Type == MaterialStockEntryType.Adjustment || existingEntry.Quantity == quantity)
                    ? (null, true)
                    : ("Оновіть сторінку й повторіть операцію.", false);
            }

            if (form.Type == MaterialStockEntryType.Adjustment)
            {
                MaterialStockItemViewModel stock = (await GetStockAsync(materialIds)).Single();
                quantity -= stock.Balance;
            }

            _dbContext.MaterialStockEntries.Add(
                new MaterialStockEntry(form.RequestId, material.Id, administratorId, form.Type, quantity, form.Note));

            try
            {
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
                return (null, false);
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_MaterialStockEntries" })
            {
                return ("Оновіть сторінку й повторіть операцію.", false);
            }
        }

        public async Task<MaterialStockPageViewModel> GetPageAsync(
            int? materialId, string? kind, int page, MaterialStockFormViewModel form)
        {
            IQueryable<MaterialMovementViewModel> entries = _dbContext.MaterialStockEntries.Select(entry => new MaterialMovementViewModel
            {
                EntryId = entry.Id,
                BookingId = null,
                MaterialId = entry.MaterialId,
                MaterialName = entry.Material.Name,
                IsMaterialDeleted = entry.Material.IsDeleted,
                Unit = entry.Material.Unit,
                Kind = entry.Type == MaterialStockEntryType.Receipt ? "receipt" : "adjustment",
                Quantity = entry.Quantity,
                CreatedAt = entry.CreatedAt,
                Note = entry.Note,
                AdministratorName = entry.Administrator.FullName
            });

            IQueryable<MaterialMovementViewModel> usage = _dbContext.BookingMaterials.Select(bookingMaterial => new MaterialMovementViewModel
            {
                EntryId = null,
                BookingId = bookingMaterial.BookingId,
                MaterialId = bookingMaterial.MaterialId,
                MaterialName = bookingMaterial.Material.Name,
                IsMaterialDeleted = bookingMaterial.Material.IsDeleted,
                Unit = bookingMaterial.Material.Unit,
                Kind = "usage",
                Quantity = -bookingMaterial.Quantity,
                CreatedAt = bookingMaterial.Booking.CompletedAt ?? bookingMaterial.Booking.CreatedAt,
                Note = null,
                AdministratorName = null
            });

            IQueryable<MaterialMovementViewModel> movements = entries.Concat(usage);

            if (materialId.HasValue)
            {
                movements = movements.Where(movement => movement.MaterialId == materialId.Value);
            }

            if (kind is "receipt" or "usage" or "adjustment")
            {
                movements = movements.Where(movement => movement.Kind == kind);
            }
            else
            {
                kind = null;
            }

            int total = await movements.CountAsync();
            int totalPages = (int)Math.Ceiling(total / (double)HistoryPageSize);
            int currentPage = Math.Clamp(page, 1, Math.Max(totalPages, 1));

            List<MaterialStockItemViewModel> activeMaterials = await GetStockAsync();

            if (form.MaterialId > 0 && activeMaterials.All(material => material.Id != form.MaterialId))
            {
                form.MaterialId = 0;
            }

            List<MaterialFilterOptionViewModel> historyMaterials = await _dbContext.Materials
                .Where(material => !material.IsDeleted ||
                    _dbContext.MaterialStockEntries.Any(entry => entry.MaterialId == material.Id) ||
                    _dbContext.BookingMaterials.Any(bookingMaterial => bookingMaterial.MaterialId == material.Id))
                .OrderBy(material => material.IsDeleted)
                .ThenBy(material => material.Name)
                .Select(material => new MaterialFilterOptionViewModel
                {
                    Id = material.Id,
                    Name = material.Name,
                    IsDeleted = material.IsDeleted
                })
                .ToListAsync();

            return new MaterialStockPageViewModel
            {
                Form = form,
                Materials = activeMaterials,
                HistoryMaterials = historyMaterials,
                Movements = await movements
                    .OrderByDescending(movement => movement.CreatedAt)
                    .ThenByDescending(movement => movement.EntryId)
                    .ThenByDescending(movement => movement.BookingId)
                    .ThenBy(movement => movement.MaterialId)
                    .Skip((currentPage - 1) * HistoryPageSize)
                    .Take(HistoryPageSize)
                    .ToListAsync(),
                MaterialId = materialId,
                Kind = kind,
                Page = currentPage,
                TotalPages = totalPages
            };
        }
    }
}
