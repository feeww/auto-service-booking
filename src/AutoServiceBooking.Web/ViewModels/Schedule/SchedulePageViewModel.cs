namespace AutoServiceBooking.Web.ViewModels
{
    public class SchedulePageViewModel
    {
        public string ViewMode { get; set; } = "week";

        public bool IsMonthView => ViewMode == "month";

        public DateTime SelectedDate { get; set; }

        public DateTime FromDate { get; set; }

        public DateTime ToDate { get; set; }

        public DateTime Today { get; set; }

        public DateTime MaxDate { get; set; }

        public DateTime PreviousPeriodDate { get; set; }

        public DateTime NextPeriodDate { get; set; }

        public bool IsCurrentPeriod { get; set; }

        public bool IsSelectedDateToday { get; set; }

        public bool IsSelectedDateSunday { get; set; }

        public bool IsSelectedDateBlocked { get; set; }

        public string? SelectedBlockReason { get; set; }

        public int TotalPeriodBookings => Days.Where(day => day.IsCurrentMonth).Sum(day => day.BookingCount);

        public BlockDateFormViewModel NewBlockedDate { get; set; } = new BlockDateFormViewModel();

        public List<ScheduleDayViewModel> Days { get; set; } = new List<ScheduleDayViewModel>();

        public List<ScheduleBookingViewModel> Bookings { get; set; } = new List<ScheduleBookingViewModel>();

        public List<BlockedDateListItemViewModel> BlockedDates { get; set; } = new List<BlockedDateListItemViewModel>();
    }
}
