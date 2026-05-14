using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/bookings")]
    [ApiController]
    public class BookingsController : ControllerBase
    {
        private readonly MySqlDbContext _context;

        public BookingsController(MySqlDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? keyword,
            [FromQuery] string? status,
            [FromQuery] int? cinemaId,
            [FromQuery] DateTime? date,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 100)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 500);

            var query =
                from booking in _context.CinemaBookings.AsNoTracking()
                join user in _context.CinemaUsers.AsNoTracking() on booking.UserId equals user.UserId
                join showtime in _context.CinemaShowtimes.AsNoTracking() on booking.ShowtimeId equals showtime.ShowtimeId
                join movie in _context.CinemaMovies.AsNoTracking() on showtime.MovieId equals movie.MovieId
                join hall in _context.CinemaHalls.AsNoTracking() on showtime.HallId equals hall.HallId
                join cinema in _context.Cinemas.AsNoTracking() on hall.CinemaId equals cinema.CinemaId
                select new { booking, user, showtime, movie, hall, cinema };

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var search = keyword.Trim().ToLower();
                query = query.Where(x =>
                    x.booking.BookingCode.ToLower().Contains(search) ||
                    x.user.FullName.ToLower().Contains(search) ||
                    x.user.Email.ToLower().Contains(search) ||
                    (x.user.Phone != null && x.user.Phone.Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x => x.booking.Status == status);
            }

            if (cinemaId.HasValue)
            {
                query = query.Where(x => x.cinema.CinemaId == cinemaId.Value);
            }

            if (date.HasValue)
            {
                var day = date.Value.Date;
                var nextDay = day.AddDays(1);
                query = query.Where(x => x.booking.CreatedAt >= day && x.booking.CreatedAt < nextDay);
            }

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(x => x.booking.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.booking.BookingId,
                    x.booking.BookingCode,
                    x.booking.UserId,
                    x.user.FullName,
                    x.user.Email,
                    x.user.Phone,
                    x.booking.ShowtimeId,
                    x.booking.TotalAmount,
                    x.booking.DiscountAmount,
                    x.booking.FinalAmount,
                    x.booking.Status,
                    x.booking.BookingChannel,
                    x.booking.CreatedAt,
                    x.booking.ConfirmedAt,
                    x.booking.CancelledAt,
                    x.booking.CancelReason,
                    MovieTitle = x.movie.Title,
                    CinemaName = x.cinema.CinemaName,
                    HallName = x.hall.HallName,
                    x.showtime.StartTime,
                    x.showtime.EndTime,
                    TicketCount = _context.CinemaTickets.Count(t => t.BookingId == x.booking.BookingId),
                    UsedTicketCount = _context.CinemaTickets.Count(t => t.BookingId == x.booking.BookingId && t.IsUsed)
                })
                .ToListAsync();

            return Ok(new { total, items });
        }

        [HttpGet("code/{code}")]
        public async Task<IActionResult> GetByCode(string code)
        {
            var bookingId = await _context.CinemaBookings.AsNoTracking()
                .Where(x => x.BookingCode == code)
                .Select(x => (int?)x.BookingId)
                .FirstOrDefaultAsync();

            return bookingId.HasValue
                ? await GetById(bookingId.Value)
                : NotFound(new { message = "Booking not found" });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var booking = await _context.CinemaBookings.AsNoTracking().FirstOrDefaultAsync(x => x.BookingId == id);
            if (booking == null)
            {
                return NotFound(new { message = "Booking not found" });
            }

            var tickets = await _context.CinemaTickets.AsNoTracking().Where(x => x.BookingId == id).ToListAsync();
            var concessions = await _context.CinemaBookingConcessions.AsNoTracking().Where(x => x.BookingId == id).ToListAsync();
            var payments = await _context.CinemaPayments.AsNoTracking().Where(x => x.BookingId == id).ToListAsync();
            return Ok(new { booking, tickets, concessions, payments });
        }

        [HttpGet("user/{userId:int}")]
        public async Task<IActionResult> GetByUser(int userId)
        {
            return Ok(await _context.CinemaBookings.AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateBookingDto dto)
        {
            if (!await _context.CinemaUsers.AnyAsync(x => x.UserId == dto.UserId && x.IsActive))
            {
                return BadRequest(new { message = "User not found" });
            }

            var showtime = await _context.CinemaShowtimes.FindAsync(dto.ShowtimeId);
            if (showtime == null)
            {
                return NotFound(new { message = "Showtime not found" });
            }

            var seats = await _context.CinemaSeats.Where(x => dto.SeatIds.Contains(x.SeatId) && x.HallId == showtime.HallId).ToListAsync();
            if (seats.Count != dto.SeatIds.Distinct().Count())
            {
                return BadRequest(new { message = "Some seats were not found" });
            }

            var unavailableSeatIds = await _context.CinemaTickets
                .Join(_context.CinemaBookings.Where(x => x.ShowtimeId == dto.ShowtimeId && x.Status != "cancelled"), t => t.BookingId, b => b.BookingId, (t, b) => t.SeatId)
                .Where(seatId => dto.SeatIds.Contains(seatId))
                .ToListAsync();
            if (unavailableSeatIds.Count > 0)
            {
                return BadRequest(new { message = "Some seats are already booked", seatIds = unavailableSeatIds });
            }

            var ticketTotal = dto.Seats.Sum(x => x.Price);
            var itemIds = dto.Concessions.Select(x => x.ItemId).Distinct().ToList();
            var items = await _context.CinemaConcessionItems.Where(x => itemIds.Contains(x.ItemId)).ToDictionaryAsync(x => x.ItemId);
            var concessionTotal = dto.Concessions.Sum(x => items.TryGetValue(x.ItemId, out var item) ? item.Price * x.Quantity : 0);
            var totalAmount = ticketTotal + concessionTotal;

            var booking = new CinemaBooking
            {
                UserId = dto.UserId,
                ShowtimeId = dto.ShowtimeId,
                BookingCode = string.IsNullOrWhiteSpace(dto.BookingCode) ? $"BT{DateTime.UtcNow:yyyyMMddHHmmssfff}" : dto.BookingCode,
                TotalAmount = totalAmount,
                DiscountAmount = dto.DiscountAmount,
                FinalAmount = Math.Max(0, totalAmount - dto.DiscountAmount),
                Status = "pending",
                BookingChannel = dto.BookingChannel ?? "web",
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                Notes = dto.Notes
            };

            _context.CinemaBookings.Add(booking);
            await _context.SaveChangesAsync();

            var seatLookup = seats.ToDictionary(x => x.SeatId);
            foreach (var requestedSeat in dto.Seats)
            {
                var seat = seatLookup[requestedSeat.SeatId];
                _context.CinemaTickets.Add(new CinemaTicket
                {
                    BookingId = booking.BookingId,
                    SeatId = seat.SeatId,
                    SeatTypeId = seat.SeatTypeId,
                    Price = requestedSeat.Price,
                    QrCode = string.IsNullOrWhiteSpace(requestedSeat.QrCode)
                        ? Guid.NewGuid().ToString("N")
                        : requestedSeat.QrCode
                });
            }

            foreach (var requestedItem in dto.Concessions)
            {
                if (!items.TryGetValue(requestedItem.ItemId, out var item))
                {
                    continue;
                }

                _context.CinemaBookingConcessions.Add(new CinemaBookingConcession
                {
                    BookingId = booking.BookingId,
                    ItemId = item.ItemId,
                    Quantity = requestedItem.Quantity,
                    UnitPrice = item.Price,
                    Subtotal = item.Price * requestedItem.Quantity
                });
            }

            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = booking.BookingId }, booking);
        }

        [HttpPost("{id:int}/payments")]
        public async Task<IActionResult> AddPayment(int id, [FromBody] PaymentDto dto)
        {
            var booking = await _context.CinemaBookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound(new { message = "Booking not found" });
            }

            var payment = new CinemaPayment
            {
                BookingId = id,
                MethodId = dto.MethodId,
                TransactionRef = dto.TransactionRef,
                Amount = dto.Amount,
                Currency = dto.Currency ?? "VND",
                Status = dto.Status ?? "pending",
                GatewayResponse = dto.GatewayResponse,
                PaidAt = dto.PaidAt
            };

            if (payment.Status == "success")
            {
                booking.Status = "confirmed";
                booking.ConfirmedAt = DateTime.UtcNow;
            }

            _context.CinemaPayments.Add(payment);
            await _context.SaveChangesAsync();
            return Ok(payment);
        }

        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id, [FromBody] CancelBookingDto dto)
        {
            var booking = await _context.CinemaBookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound(new { message = "Booking not found" });
            }

            booking.Status = "cancelled";
            booking.CancelReason = dto.Reason;
            booking.CancelledAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return Ok(booking);
        }

        [HttpPost("{id:int}/check-in")]
        public async Task<IActionResult> CheckIn(int id, [FromBody] TicketCheckInDto dto)
        {
            var booking = await _context.CinemaBookings.FirstOrDefaultAsync(x => x.BookingId == id);
            if (booking == null)
            {
                return NotFound(new { message = "Booking not found" });
            }

            if (booking.Status == "cancelled")
            {
                return BadRequest(new { message = "Booking has been cancelled" });
            }

            var ticketsQuery = _context.CinemaTickets.Where(x => x.BookingId == id);
            if (dto.TicketId.HasValue)
            {
                ticketsQuery = ticketsQuery.Where(x => x.TicketId == dto.TicketId.Value);
            }

            if (!string.IsNullOrWhiteSpace(dto.QrCode))
            {
                var qrCode = dto.QrCode.Trim();
                ticketsQuery = ticketsQuery.Where(x => x.QrCode == qrCode);
            }

            var tickets = await ticketsQuery.ToListAsync();
            if (tickets.Count == 0)
            {
                return NotFound(new { message = "Ticket not found for this booking" });
            }

            var usedTickets = tickets.Where(x => x.IsUsed).ToList();
            if (usedTickets.Count > 0)
            {
                return Conflict(new
                {
                    message = "Ticket has already been checked in",
                    tickets = usedTickets.Select(x => new { x.TicketId, x.QrCode, x.UsedAt, x.CheckedBy })
                });
            }

            var now = DateTime.UtcNow;
            foreach (var ticket in tickets)
            {
                ticket.IsUsed = true;
                ticket.UsedAt = now;
                ticket.CheckedBy = dto.CheckedBy;
            }

            await _context.SaveChangesAsync();
            return Ok(new
            {
                message = "Check-in successful",
                booking.BookingId,
                booking.BookingCode,
                checkedAt = now,
                checkedTicketCount = tickets.Count,
                tickets = tickets.Select(x => new { x.TicketId, x.QrCode, x.IsUsed, x.UsedAt, x.CheckedBy })
            });
        }
    }

    public class CreateBookingDto
    {
        public string? BookingCode { get; set; }
        public int UserId { get; set; }
        public int ShowtimeId { get; set; }
        public List<BookingSeatDto> Seats { get; set; } = new();
        public List<BookingConcessionDto> Concessions { get; set; } = new();
        public decimal DiscountAmount { get; set; }
        public string? BookingChannel { get; set; }
        public string? Notes { get; set; }
        public List<int> SeatIds => Seats.Select(x => x.SeatId).ToList();
    }

    public class BookingSeatDto
    {
        public int SeatId { get; set; }
        public decimal Price { get; set; }
        public string? QrCode { get; set; }
    }

    public class BookingConcessionDto
    {
        public int ItemId { get; set; }
        public byte Quantity { get; set; } = 1;
    }

    public class PaymentDto
    {
        public byte MethodId { get; set; }
        public string? TransactionRef { get; set; }
        public decimal Amount { get; set; }
        public string? Currency { get; set; }
        public string? Status { get; set; }
        public string? GatewayResponse { get; set; }
        public DateTime? PaidAt { get; set; }
    }

    public class CancelBookingDto
    {
        public string? Reason { get; set; }
    }

    public class TicketCheckInDto
    {
        public int? TicketId { get; set; }
        public string? QrCode { get; set; }
        public int? CheckedBy { get; set; }
    }
}
