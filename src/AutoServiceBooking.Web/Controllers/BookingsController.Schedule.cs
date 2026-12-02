using AutoServiceBooking.Web.Extensions;
using AutoServiceBooking.Web.Models;
using AutoServiceBooking.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AutoServiceBooking.Web.Controllers
{
    public partial class BookingsController
    {
        private const int ScheduleDaysCount = 7;
        private static readonly DateTime LastScheduleDate = new(2100, 12, 31);

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Schedule(DateTime? date, string? view = "week")
        {
            string viewMode = NormalizeScheduleView(view);
            bool isMonthView = viewMode == "month";
            DateTime today = DateTime.Today;
            DateTime selectedDate = (date ?? today).Date;

            if (selectedDate.Year < 2000 || selectedDate > LastScheduleDate)
            {
                selectedDate = today;
            }

            DateTime fromDate;
            DateTime toDate;
            DateTime previousPeriodDate;
            DateTime nextPeriodDate;
            bool isCurrentPeriod;

            if (isMonthView)
            {
                DateTime monthStart = new DateTime(selectedDate.Year, selectedDate.Month, 1);
                DateTime monthEnd = monthStart.AddMonths(1).AddDays(-1);
                DateTime currentMonthStart = new DateTime(today.Year, today.Month, 1);
                DateTime previousMonthStart = monthStart.AddMonths(-1);
                DateTime nextMonthStart = monthStart.AddMonths(1);

                fromDate = GetWeekStart(monthStart);
                toDate = GetWeekStart(monthEnd).AddDays(ScheduleDaysCount - 1);
                previousPeriodDate = previousMonthStart == currentMonthStart ? today : previousMonthStart;
                nextPeriodDate = nextMonthStart == currentMonthStart ? today : nextMonthStart;
                isCurrentPeriod = monthStart == currentMonthStart;
            }
            else
            {
                DateTime currentWeekStart = GetWeekStart(today);
                fromDate = GetWeekStart(selectedDate);
                toDate = fromDate.AddDays(ScheduleDaysCount - 1);
                DateTime previousWeekStart = fromDate.AddDays(-ScheduleDaysCount);
                DateTime nextWeekStart = fromDate.AddDays(ScheduleDaysCount);

                previousPeriodDate = previousWeekStart == currentWeekStart ? today : previousWeekStart;
                nextPeriodDate = nextWeekStart == currentWeekStart ? today : nextWeekStart;
                isCurrentPeriod = fromDate == currentWeekStart;
            }

            int daysCount = (toDate - fromDate).Days + 1;
            (DateTime scheduleStartUtc, DateTime scheduleEndUtc) = _scheduleService.GetLocalDateUtcRange(fromDate, toDate.AddDays(1));

            List<Booking> scheduleBookings = await _dbContext.Bookings
                .Include(booking => booking.AutoService)
                .Include(booking => booking.Vehicle)
                .Include(booking => booking.GuestVehicle)
                .Where(booking => booking.ScheduledAt >= scheduleStartUtc && booking.ScheduledAt < scheduleEndUtc)
                .OrderBy(booking => booking.ScheduledAt)
                .ToListAsync();

            List<BlockedDate> periodBlockedDates = await _dbContext.BlockedDates
                .Where(blockedDate => blockedDate.Date >= fromDate && blockedDate.Date <= toDate)
                .ToListAsync();

            List<BlockedDate> upcomingBlockedDates = await _dbContext.BlockedDates
                .Where(blockedDate => blockedDate.Date >= today)
                .OrderBy(blockedDate => blockedDate.Date)
                .ToListAsync();

            Dictionary<DateTime, BlockedDate> blockedDateMap = periodBlockedDates
                .GroupBy(blockedDate => blockedDate.Date.Date)
                .ToDictionary(group => group.Key, group => group.First());

            Dictionary<DateTime, int> bookingCountByDate = scheduleBookings
                .GroupBy(booking => booking.ScheduledAt.ToLocalTime().Date)
                .ToDictionary(group => group.Key, group => group.Count());

            (DateTime selectedStartUtc, DateTime selectedEndUtc) = _scheduleService.GetLocalDateUtcRange(selectedDate, selectedDate.AddDays(1));
            blockedDateMap.TryGetValue(selectedDate, out BlockedDate? selectedBlockedDate);

            SchedulePageViewModel model = new SchedulePageViewModel
            {
                ViewMode = viewMode,
                SelectedDate = selectedDate,
                FromDate = fromDate,
                ToDate = toDate,
                Today = today,
                MaxDate = LastScheduleDate,
                PreviousPeriodDate = previousPeriodDate,
                NextPeriodDate = nextPeriodDate,
                IsCurrentPeriod = isCurrentPeriod,
                IsSelectedDateToday = selectedDate == today,
                IsSelectedDateSunday = selectedDate.DayOfWeek == DayOfWeek.Sunday,
                IsSelectedDateBlocked = selectedBlockedDate != null,
                SelectedBlockReason = selectedBlockedDate?.Reason,
                NewBlockedDate = new BlockDateFormViewModel { Date = selectedDate < today ? today : selectedDate },
                Days = Enumerable.Range(0, daysCount)
                    .Select(index => fromDate.AddDays(index))
                    .Select(day => new ScheduleDayViewModel
                    {
                        Date = day,
                        BookingCount = bookingCountByDate.GetValueOrDefault(day),
                        IsSelected = day == selectedDate,
                        IsToday = day == today,
                        IsPast = day < today,
                        IsSunday = day.DayOfWeek == DayOfWeek.Sunday,
                        IsCurrentMonth = !isMonthView || day.Month == selectedDate.Month,
                        IsBlocked = blockedDateMap.ContainsKey(day),
                        BlockReason = blockedDateMap.TryGetValue(day, out BlockedDate? blockedDate) ? blockedDate.Reason : null
                    })
                    .ToList(),
                Bookings = scheduleBookings
                    .Where(booking => booking.ScheduledAt >= selectedStartUtc && booking.ScheduledAt < selectedEndUtc)
                    .Select(booking => new ScheduleBookingViewModel
                    {
                        Id = booking.Id,
                        ScheduledAt = booking.ScheduledAt.ToLocalTime(),
                        CustomerName = booking.CustomerName,
                        CustomerPhone = booking.CustomerPhone,
                        AutoServiceName = booking.AutoService.Name,
                        VehicleTitle = booking.GetVehicleTitle(),
                        StatusName = booking.Status.GetDisplayName(),
                        StatusCssClass = GetStatusCssClass(booking.Status)
                    })
                    .ToList(),
                BlockedDates = upcomingBlockedDates
                    .Select(blockedDate => new BlockedDateListItemViewModel
                    {
                        Id = blockedDate.Id,
                        Date = blockedDate.Date,
                        Reason = blockedDate.Reason
                    })
                    .ToList()
            };

            return View(model);
        }

        private static string NormalizeScheduleView(string? view)
        {
            return string.Equals(view, "month", StringComparison.OrdinalIgnoreCase) ? "month" : "week";
        }

        private static DateTime GetWeekStart(DateTime date)
        {
            int daysSinceMonday = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            return date.Date.AddDays(-daysSinceMonday);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BlockDate(BlockDateFormViewModel formModel, string? view)
        {
            string? routeView = NormalizeScheduleView(view) == "month" ? "month" : null;
            DateTime date = formModel.Date.Date;

            if (!ModelState.IsValid || date > LastScheduleDate)
            {
                TempData["ErrorMessage"] = "Вкажіть коректну дату й причину до 200 символів.";
                return RedirectToAction(nameof(Schedule), new { view = routeView });
            }

            if (date < DateTime.Today)
            {
                TempData["ErrorMessage"] = "Не можна заблокувати дату в минулому.";
                return RedirectToAction(nameof(Schedule), new { view = routeView });
            }

            if (await _dbContext.BlockedDates.AnyAsync(blockedDate => blockedDate.Date == date))
            {
                TempData["ErrorMessage"] = "Ця дата вже заблокована.";
                return RedirectToAction(nameof(Schedule), new { date = date.ToString("yyyy-MM-dd"), view = routeView });
            }

            try
            {
                _dbContext.BlockedDates.Add(new BlockedDate(date, formModel.Reason));
                await _dbContext.SaveChangesAsync();
                TempData["SuccessMessage"] = "Дату заблоковано для нових записів.";
            }
            catch (ArgumentException exception)
            {
                TempData["ErrorMessage"] = exception.Message;
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_BlockedDates_Date" })
            {
                TempData["ErrorMessage"] = "Ця дата вже заблокована.";
            }

            return RedirectToAction(nameof(Schedule), new { date = date.ToString("yyyy-MM-dd"), view = routeView });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnblockDate(int id, string? view)
        {
            BlockedDate? blockedDate = await _dbContext.BlockedDates.FirstOrDefaultAsync(currentDate => currentDate.Id == id);

            if (blockedDate == null)
            {
                return NotFound();
            }

            string? routeView = NormalizeScheduleView(view) == "month" ? "month" : null;
            DateTime date = blockedDate.Date;
            _dbContext.BlockedDates.Remove(blockedDate);
            await _dbContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Дату знову відкрито для записів.";
            return RedirectToAction(nameof(Schedule), new { date = date.ToString("yyyy-MM-dd"), view = routeView });
        }

        private async Task FillAdminAvailabilityAsync(BookingListPageViewModel model)
        {
            model.WorkDayStartHour = _scheduleService.WorkDayStartHour;
            model.WorkDayEndHour = _scheduleService.WorkDayEndHour;
            model.SlotStepMinutes = _scheduleService.SlotStepMinutes;

            DateTime fromDate = DateTime.Today;
            DateTime toDate = fromDate.AddDays(30);

            List<BlockedDate> blockedDates = await _scheduleService.GetBlockedDatesAsync(fromDate, toDate);

            model.BlockedDates = blockedDates
                .Select(blockedDate => new BookingBlockedDateViewModel
                {
                    DateValue = blockedDate.Date.ToString("yyyy-MM-dd"),
                    DisplayDate = blockedDate.Date.ToString("dd.MM.yyyy"),
                    Reason = blockedDate.Reason
                })
                .ToList();

            List<Booking> occupiedBookings = await _scheduleService.GetOccupiedBookingsAsync(fromDate, toDate);

            model.OccupiedIntervals = occupiedBookings
                .Select(booking =>
                {
                    DateTime localStart = booking.ScheduledAt.ToLocalTime();
                    DateTime localEnd = localStart.AddMinutes(_scheduleService.GetBookingDurationMinutes(booking));

                    return new BookingOccupiedIntervalViewModel
                    {
                        BookingId = booking.Id,
                        DateValue = localStart.ToString("yyyy-MM-dd"),
                        StartTime = localStart.ToString("HH:mm"),
                        EndTime = localEnd.ToString("HH:mm"),
                        Label = $"Заявка #{booking.Id}"
                    };
                })
                .ToList();
        }

    }
}
