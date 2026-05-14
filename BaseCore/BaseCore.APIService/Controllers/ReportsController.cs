using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/reports")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private static readonly string[] CompletedBookingStatuses =
        {
            "confirmed",
            "completed",
            "paid"
        };

        private static readonly string[] PaidPaymentStatuses =
        {
            "success",
            "paid"
        };

        private static readonly string[] RefundedPaymentStatuses =
        {
            "refund",
            "refunded"
        };

        private readonly MySqlDbContext _context;

        public ReportsController(MySqlDbContext context)
        {
            _context = context;
        }

        [HttpGet("revenue")]
        public async Task<IActionResult> GetRevenue(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] int? cinemaId,
            [FromQuery] int? year,
            [FromQuery] int? month)
        {
            var currentDate = DateTime.UtcNow.Date;
            var reportYear = year ?? fromDate?.Year ?? currentDate.Year;
            var selectedMonth = month ?? (reportYear == currentDate.Year ? currentDate.Month : 1);

            if (reportYear < 2000 || reportYear > currentDate.Year + 1)
            {
                return BadRequest(new
                {
                    message = "Year is outside the supported reporting range"
                });
            }

            if (selectedMonth < 1 || selectedMonth > 12)
            {
                return BadRequest(new
                {
                    message = "Month must be between 1 and 12"
                });
            }

            var from = year.HasValue
                ? new DateTime(reportYear, 1, 1)
                : (fromDate ?? new DateTime(reportYear, 1, 1)).Date;
            var to = year.HasValue
                ? new DateTime(reportYear, 12, 31)
                : (toDate ?? currentDate).Date;

            if (to < from)
            {
                return BadRequest(new
                {
                    message = "ToDate must be greater than or equal to FromDate"
                });
            }

            if (cinemaId.HasValue)
            {
                var cinemaExists = await _context.Cinemas
                    .AsNoTracking()
                    .AnyAsync(x => x.CinemaId == cinemaId.Value);

                if (!cinemaExists)
                {
                    return NotFound(new
                    {
                        message = "Cinema not found"
                    });
                }
            }

            var toExclusive = to.AddDays(1);
            var selectedMonthFrom = new DateTime(reportYear, selectedMonth, 1);
            var selectedMonthToExclusive = selectedMonthFrom.AddMonths(1);

            var paidBookingIds = _context.CinemaPayments
                .AsNoTracking()
                .Where(payment => PaidPaymentStatuses.Contains(payment.Status))
                .Select(payment => payment.BookingId);

            var query = _context.CinemaBookings
                .AsNoTracking()
                .Join(
                    _context.CinemaShowtimes.AsNoTracking(),
                    booking => booking.ShowtimeId,
                    showtime => showtime.ShowtimeId,
                    (booking, showtime) => new
                    {
                        Booking = booking,
                        Showtime = showtime
                    })
                .Join(
                    _context.CinemaHalls.AsNoTracking(),
                    data => data.Showtime.HallId,
                    hall => hall.HallId,
                    (data, hall) => new
                    {
                        data.Booking,
                        data.Showtime,
                        Hall = hall
                    })
                .Join(
                    _context.Cinemas.AsNoTracking(),
                    data => data.Hall.CinemaId,
                    cinema => cinema.CinemaId,
                    (data, cinema) => new
                    {
                        data.Booking,
                        data.Showtime,
                        data.Hall,
                        Cinema = cinema
                    })
                .Join(
                    _context.CinemaMovies.AsNoTracking(),
                    data => data.Showtime.MovieId,
                    movie => movie.MovieId,
                    (data, movie) => new
                    {
                        data.Booking,
                        data.Showtime,
                        data.Hall,
                        data.Cinema,
                        Movie = movie,
                        SoldAt = data.Booking.ConfirmedAt ?? data.Booking.CreatedAt
                    })
                .Where(x =>
                    (
                        CompletedBookingStatuses.Contains(x.Booking.Status)
                        || paidBookingIds.Contains(x.Booking.BookingId)
                    )
                    && x.SoldAt >= from
                    && x.SoldAt < toExclusive
                );

            if (cinemaId.HasValue)
            {
                query = query.Where(x => x.Cinema.CinemaId == cinemaId.Value);
            }

            var bookings = await query
                .Select(x => new RevenueBookingRow
                {
                    BookingId = x.Booking.BookingId,
                    CinemaId = x.Cinema.CinemaId,
                    CinemaName = x.Cinema.CinemaName,
                    MovieId = x.Movie.MovieId,
                    MovieTitle = x.Movie.Title,
                    ShowtimeId = x.Showtime.ShowtimeId,
                    SoldAt = x.SoldAt,
                    Revenue = x.Booking.FinalAmount
                })
                .ToListAsync();

            var bookingIds = bookings
                .Select(x => x.BookingId)
                .ToList();

            var ticketRows = bookingIds.Count == 0
                ? new List<RevenueTicketRow>()
                : await _context.CinemaTickets
                    .AsNoTracking()
                    .Where(ticket => bookingIds.Contains(ticket.BookingId))
                    .Join(
                        _context.CinemaSeatTypes.AsNoTracking(),
                        ticket => ticket.SeatTypeId,
                        seatType => seatType.SeatTypeId,
                        (ticket, seatType) => new RevenueTicketRow
                        {
                            BookingId = ticket.BookingId,
                            SeatTypeId = ticket.SeatTypeId,
                            SeatTypeName = seatType.TypeName,
                            Price = ticket.Price
                        })
                    .ToListAsync();

            var ticketCounts = ticketRows
                .GroupBy(x => x.BookingId)
                .ToDictionary(group => group.Key, group => group.Count());

            foreach (var booking in bookings)
            {
                booking.Tickets = ticketCounts.TryGetValue(booking.BookingId, out var tickets)
                    ? tickets
                    : 0;
            }

            var items = bookings
                .GroupBy(x => new
                {
                    x.CinemaId,
                    x.CinemaName
                })
                .Select(group => new RevenueCinemaSummary
                {
                    CinemaId = group.Key.CinemaId,
                    CinemaName = group.Key.CinemaName,
                    TotalBookings = group.Count(),
                    TotalTickets = group.Sum(x => x.Tickets),
                    TotalRevenue = group.Sum(x => x.Revenue)
                })
                .OrderByDescending(x => x.TotalRevenue)
                .ToList();

            var dailyDetails = bookings
                .GroupBy(x => new
                {
                    Date = x.SoldAt.Date,
                    x.CinemaId,
                    x.CinemaName,
                    x.MovieId,
                    x.MovieTitle
                })
                .Select(group => new RevenueDailyDetail
                {
                    Date = group.Key.Date,
                    CinemaId = group.Key.CinemaId,
                    CinemaName = group.Key.CinemaName,
                    MovieId = group.Key.MovieId,
                    MovieTitle = group.Key.MovieTitle,
                    TotalBookings = group.Count(),
                    TotalTickets = group.Sum(x => x.Tickets),
                    TotalRevenue = group.Sum(x => x.Revenue)
                })
                .OrderByDescending(x => x.Date)
                .ThenBy(x => x.CinemaName)
                .ThenBy(x => x.MovieTitle)
                .ToList();

            var monthlyRevenue = Enumerable.Range(1, 12)
                .Select(monthNumber =>
                {
                    var monthBookings = bookings
                        .Where(x => x.SoldAt.Month == monthNumber)
                        .ToList();

                    return new RevenueMonthlySummary
                    {
                        Month = monthNumber,
                        Label = $"Tháng {monthNumber}",
                        TotalBookings = monthBookings.Count,
                        TotalTickets = monthBookings.Sum(x => x.Tickets),
                        TotalRevenue = monthBookings.Sum(x => x.Revenue)
                    };
                })
                .ToList();

            var revenueBySeatType = ticketRows
                .GroupBy(x => new
                {
                    x.SeatTypeId,
                    x.SeatTypeName
                })
                .Select(group => new RevenueSeatTypeSummary
                {
                    SeatTypeId = group.Key.SeatTypeId,
                    SeatTypeName = group.Key.SeatTypeName,
                    TotalTickets = group.Count(),
                    TotalRevenue = group.Sum(x => x.Price)
                })
                .OrderByDescending(x => x.TotalRevenue)
                .ToList();

            var selectedMonthBookings = bookings
                .Where(x => x.SoldAt >= selectedMonthFrom && x.SoldAt < selectedMonthToExclusive)
                .ToList();

            var revenueByMovie = selectedMonthBookings
                .GroupBy(x => new
                {
                    x.MovieId,
                    x.MovieTitle
                })
                .Select(group => new RevenueMovieSummary
                {
                    MovieId = group.Key.MovieId,
                    MovieTitle = group.Key.MovieTitle,
                    TotalBookings = group.Count(),
                    TotalTickets = group.Sum(x => x.Tickets),
                    TotalRevenue = group.Sum(x => x.Revenue)
                })
                .OrderByDescending(x => x.TotalRevenue)
                .Take(8)
                .ToList();

            var ticketStatusSummary = await BuildTicketStatusSummary(
                selectedMonthFrom,
                selectedMonthToExclusive,
                cinemaId);

            return Ok(new RevenueReportResponse
            {
                Year = reportYear,
                Month = selectedMonth,
                FromDate = from,
                ToDate = to,
                CinemaId = cinemaId,
                TotalBookings = bookings.Count,
                TotalTickets = bookings.Sum(x => x.Tickets),
                TotalRevenue = bookings.Sum(x => x.Revenue),
                Items = items,
                DailyDetails = dailyDetails,
                MonthlyRevenue = monthlyRevenue,
                RevenueBySeatType = revenueBySeatType,
                RevenueByMovie = revenueByMovie,
                TicketStatusSummary = ticketStatusSummary
            });
        }

        private async Task<List<RevenueTicketStatusSummary>> BuildTicketStatusSummary(
            DateTime from,
            DateTime toExclusive,
            int? cinemaId)
        {
            var statusQuery = _context.CinemaBookings
                .AsNoTracking()
                .Join(
                    _context.CinemaShowtimes.AsNoTracking(),
                    booking => booking.ShowtimeId,
                    showtime => showtime.ShowtimeId,
                    (booking, showtime) => new
                    {
                        Booking = booking,
                        Showtime = showtime
                    })
                .Join(
                    _context.CinemaHalls.AsNoTracking(),
                    data => data.Showtime.HallId,
                    hall => hall.HallId,
                    (data, hall) => new
                    {
                        data.Booking,
                        data.Showtime,
                        Hall = hall,
                        EventAt = data.Booking.CancelledAt ?? data.Booking.ConfirmedAt ?? data.Booking.CreatedAt
                    })
                .Where(x => x.EventAt >= from && x.EventAt < toExclusive);

            if (cinemaId.HasValue)
            {
                statusQuery = statusQuery.Where(x => x.Hall.CinemaId == cinemaId.Value);
            }

            var monthBookings = await statusQuery
                .Select(x => new RevenueBookingStatusRow
                {
                    BookingId = x.Booking.BookingId,
                    Status = x.Booking.Status
                })
                .ToListAsync();

            var monthBookingIds = monthBookings
                .Select(x => x.BookingId)
                .ToList();

            if (monthBookingIds.Count == 0)
            {
                return CreateTicketStatusSummary(new List<RevenueTicketStatusRow>());
            }

            var ticketCounts = await _context.CinemaTickets
                .AsNoTracking()
                .Where(ticket => monthBookingIds.Contains(ticket.BookingId))
                .GroupBy(ticket => ticket.BookingId)
                .Select(group => new
                {
                    BookingId = group.Key,
                    Count = group.Count()
                })
                .ToDictionaryAsync(x => x.BookingId, x => x.Count);

            var payments = await _context.CinemaPayments
                .AsNoTracking()
                .Where(payment => monthBookingIds.Contains(payment.BookingId))
                .Select(payment => new
                {
                    payment.BookingId,
                    payment.Status,
                    payment.RefundAmount,
                    payment.RefundedAt
                })
                .ToListAsync();

            var paidBookingIds = payments
                .Where(payment => PaidPaymentStatuses.Contains((payment.Status ?? string.Empty).ToLower()))
                .Select(payment => payment.BookingId)
                .ToHashSet();

            var refundedBookingIds = payments
                .Where(payment =>
                    RefundedPaymentStatuses.Contains((payment.Status ?? string.Empty).ToLower())
                    || payment.RefundAmount.GetValueOrDefault() > 0
                    || payment.RefundedAt.HasValue)
                .Select(payment => payment.BookingId)
                .ToHashSet();

            var statusRows = monthBookings
                .Select(booking => new RevenueTicketStatusRow
                {
                    Status = GetTicketStatusKey(
                        booking.Status,
                        paidBookingIds.Contains(booking.BookingId),
                        refundedBookingIds.Contains(booking.BookingId)),
                    Tickets = ticketCounts.TryGetValue(booking.BookingId, out var tickets)
                        ? tickets
                        : 0
                })
                .ToList();

            return CreateTicketStatusSummary(statusRows);
        }

        private static List<RevenueTicketStatusSummary> CreateTicketStatusSummary(List<RevenueTicketStatusRow> rows)
        {
            var labels = new Dictionary<string, string>
            {
                ["sold"] = "Vé bán thành công",
                ["refunded"] = "Vé hủy/hoàn tiền",
                ["pending"] = "Vé chờ xử lý"
            };

            var order = new Dictionary<string, int>
            {
                ["sold"] = 1,
                ["refunded"] = 2,
                ["pending"] = 3
            };

            return labels
                .Select(label =>
                {
                    var statusRows = rows
                        .Where(x => x.Status == label.Key)
                        .ToList();

                    return new RevenueTicketStatusSummary
                    {
                        Status = label.Key,
                        Label = label.Value,
                        TotalBookings = statusRows.Count,
                        TotalTickets = statusRows.Sum(x => x.Tickets)
                    };
                })
                .OrderBy(x => order[x.Status])
                .ToList();
        }

        private static string GetTicketStatusKey(string? status, bool hasPaidPayment, bool hasRefund)
        {
            var normalizedStatus = (status ?? string.Empty).Trim().ToLower();

            if (hasRefund || normalizedStatus == "cancelled" || normalizedStatus == "canceled" || normalizedStatus == "refunded")
            {
                return "refunded";
            }

            if (CompletedBookingStatuses.Contains(normalizedStatus) || hasPaidPayment)
            {
                return "sold";
            }

            return "pending";
        }

        private class RevenueBookingRow
        {
            public int BookingId { get; set; }
            public int CinemaId { get; set; }
            public string CinemaName { get; set; } = string.Empty;
            public int MovieId { get; set; }
            public string MovieTitle { get; set; } = string.Empty;
            public int ShowtimeId { get; set; }
            public DateTime SoldAt { get; set; }
            public int Tickets { get; set; }
            public decimal Revenue { get; set; }
        }

        private class RevenueTicketRow
        {
            public int BookingId { get; set; }
            public byte SeatTypeId { get; set; }
            public string SeatTypeName { get; set; } = string.Empty;
            public decimal Price { get; set; }
        }

        private class RevenueBookingStatusRow
        {
            public int BookingId { get; set; }
            public string Status { get; set; } = string.Empty;
        }

        private class RevenueTicketStatusRow
        {
            public string Status { get; set; } = string.Empty;
            public int Tickets { get; set; }
        }
    }

    public class RevenueReportResponse
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int? CinemaId { get; set; }
        public int TotalBookings { get; set; }
        public int TotalTickets { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<RevenueCinemaSummary> Items { get; set; } = new();
        public List<RevenueDailyDetail> DailyDetails { get; set; } = new();
        public List<RevenueMonthlySummary> MonthlyRevenue { get; set; } = new();
        public List<RevenueSeatTypeSummary> RevenueBySeatType { get; set; } = new();
        public List<RevenueMovieSummary> RevenueByMovie { get; set; } = new();
        public List<RevenueTicketStatusSummary> TicketStatusSummary { get; set; } = new();
    }

    public class RevenueCinemaSummary
    {
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public int TotalTickets { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class RevenueDailyDetail
    {
        public DateTime Date { get; set; }
        public int CinemaId { get; set; }
        public string CinemaName { get; set; } = string.Empty;
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public int TotalTickets { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class RevenueMonthlySummary
    {
        public int Month { get; set; }
        public string Label { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public int TotalTickets { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class RevenueSeatTypeSummary
    {
        public byte SeatTypeId { get; set; }
        public string SeatTypeName { get; set; } = string.Empty;
        public int TotalTickets { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class RevenueMovieSummary
    {
        public int MovieId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public int TotalTickets { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class RevenueTicketStatusSummary
    {
        public string Status { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public int TotalBookings { get; set; }
        public int TotalTickets { get; set; }
    }
}
