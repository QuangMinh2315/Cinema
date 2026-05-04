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
            try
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

                var seatIds = dto.Seats.Select(x => x.SeatId).Distinct().ToList();
                var seats = await _context.CinemaSeats.Where(x => seatIds.Contains(x.SeatId) && x.HallId == showtime.HallId).ToListAsync();
                if (seats.Count != seatIds.Count)
                {
                    return BadRequest(new { message = "Some seats were not found" });
                }

                var unavailableSeatIds = await _context.CinemaTickets
                    .Join(_context.CinemaBookings.Where(x => x.ShowtimeId == dto.ShowtimeId && x.Status != "cancelled"), t => t.BookingId, b => b.BookingId, (t, b) => t.SeatId)
                    .Where(seatId => seatIds.Contains(seatId))
                    .ToListAsync();
                if (unavailableSeatIds.Count > 0)
                {
                    return BadRequest(new { message = "Some seats are already booked", seatIds = unavailableSeatIds });
                }

                var ticketTotal = dto.Seats.Sum(x => x.Price);
                var itemIds = dto.Concessions.Select(x => x.ItemId).Distinct().ToList();
                var items = itemIds.Count > 0
                    ? await _context.CinemaConcessionItems.Where(x => itemIds.Contains(x.ItemId)).ToDictionaryAsync(x => x.ItemId)
                    : new Dictionary<int, CinemaConcessionItem>();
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
                    if (!seatLookup.TryGetValue(requestedSeat.SeatId, out var seat))
                        continue;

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
                        continue;

                    _context.CinemaBookingConcessions.Add(new CinemaBookingConcession
                    {
                        BookingId = booking.BookingId,
                        ItemId = item.ItemId,
                        Quantity = requestedItem.Quantity,
                        UnitPrice = item.Price
                    });
                }

                await _context.SaveChangesAsync();
                return CreatedAtAction(nameof(GetById), new { id = booking.BookingId }, booking);
            }
            catch (DbUpdateException dbEx)
            {
                var innerMsg = dbEx.InnerException?.Message ?? dbEx.Message;
                Console.WriteLine($"[BookingsController] DB Error: {innerMsg}");
                return StatusCode(500, new { message = $"Database error: {innerMsg}" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[BookingsController] Error: {ex}");
                return StatusCode(500, new { message = ex.Message });
            }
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
}
