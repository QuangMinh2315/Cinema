using BaseCore.Common;
using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BaseCore.APIService.Data
{
    public static class CinemaDemoSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<MySqlDbContext>();

            try
            {
                if (db.Database.IsRelational())
                {
                    try
                    {
                        await db.Database.MigrateAsync();
                    }
                    catch (Exception ex) when (IsExistingSchemaMigrationError(ex))
                    {
                        Console.WriteLine($"[Seed] Existing cinema schema detected, continuing with demo data seed: {ex.GetBaseException().Message}");
                    }
                }
                else
                {
                    await db.Database.EnsureCreatedAsync();
                }

                await SeedLookups(db);
                await SeedUsers(db);
                await SeedCinemas(db);
                await SeedMovies(db);
                await SeedConcessions(db);
                await SeedPromotions(db);
                await SeedTicketPrices(db);
                await SeedShowtimes(db);
                await SeedBookings(db);
                await SeedReviews(db);
                await SeedNotifications(db);
                await SeedSeatLocks(db);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Seed] Skipped demo data seed: {ex.Message}");
            }
        }

        private static bool IsExistingSchemaMigrationError(Exception ex)
        {
            var message = ex.GetBaseException().Message;
            return message.Contains("already an object named", StringComparison.OrdinalIgnoreCase)
                || message.Contains("already exists", StringComparison.OrdinalIgnoreCase);
        }

        private static async Task SeedLookups(MySqlDbContext db)
        {
            await EnsureRole(db, 1, "customer", "Online ticket customer");
            await EnsureRole(db, 2, "ticket_staff", "Cinema ticket staff");
            await EnsureRole(db, 3, "cinema_manager", "Cinema manager");
            await EnsureRole(db, 4, "admin", "System administrator");

            await EnsureHallType(db, 1, "2D", "Standard 2D hall", 0);
            await EnsureHallType(db, 2, "3D", "3D hall", 10);
            await EnsureHallType(db, 3, "IMAX", "IMAX hall", 25);

            await EnsureSeatType(db, 1, "Standard", "Standard seat", 0);
            await EnsureSeatType(db, 2, "VIP", "VIP seat", 20000);
            await EnsureSeatType(db, 3, "Couple", "Couple seat", 50000);

            await EnsureDayType(db, 1, "Weekday", "Monday to Friday");
            await EnsureDayType(db, 2, "Weekend", "Saturday and Sunday");
            await EnsureDayType(db, 3, "Holiday", "Public holiday");

            await EnsureGenre(db, "Action");
            await EnsureGenre(db, "Adventure");
            await EnsureGenre(db, "Animation");
            await EnsureGenre(db, "Comedy");
            await EnsureGenre(db, "Drama");
            await EnsureGenre(db, "Horror");
            await EnsureGenre(db, "Sci-Fi");
            await EnsureGenre(db, "Romance");

            await EnsureCountry(db, "Vietnam", "VN");
            await EnsureCountry(db, "United States", "US");
            await EnsureCountry(db, "Japan", "JP");
            await EnsureCountry(db, "South Korea", "KR");

            await EnsurePaymentMethod(db, 1, "MoMo", "MoMo");
            await EnsurePaymentMethod(db, 2, "ZaloPay", "ZaloPay");
            await EnsurePaymentMethod(db, 3, "VNPay", "VNPay");
            await EnsurePaymentMethod(db, 4, "Visa / Mastercard", "Card");
            await EnsurePaymentMethod(db, 5, "ATM Noi Dia", "Bank");
        }

        private static async Task SeedUsers(MySqlDbContext db)
        {
            await EnsureUser(db, 1, "Demo Customer", "customer@basecore.local", "customer123", "0900000001");
            await EnsureUser(db, 1, "Lan Nguyen", "lan.nguyen@basecore.local", "customer123", "0900000004");
            await EnsureUser(db, 1, "Minh Tran", "minh.tran@basecore.local", "customer123", "0900000005");
            await EnsureUser(db, 4, "Administrator", "admin@basecore.local", "admin123", "0900000002");
            await EnsureUser(db, 3, "Cinema Manager", "manager@basecore.local", "manager123", "0900000003");
            await EnsureUser(db, 2, "Ticket Staff", "staff@basecore.local", "staff123", "0900000006");
        }

        private static async Task SeedCinemas(MySqlDbContext db)
        {
            var chain = await db.CinemaChains.FirstOrDefaultAsync(x => x.ChainName == "CineVerse");
            if (chain == null)
            {
                chain = new CinemaChain
                {
                    ChainName = "CineVerse",
                    Website = "https://cineverse.local"
                };
                db.CinemaChains.Add(chain);
                await db.SaveChangesAsync();
            }

            var cinemas = new[]
            {
                new CinemaSeed("CineVerse Nguyen Trai", "72 Nguyen Trai, District 1", "Ho Chi Minh", "District 1"),
                new CinemaSeed("CineVerse Landmark", "720A Dien Bien Phu, Binh Thanh", "Ho Chi Minh", "Binh Thanh"),
                new CinemaSeed("CineVerse My Dinh", "2 Le Duc Tho, Nam Tu Liem", "Ha Noi", "Nam Tu Liem"),
                new CinemaSeed("CineVerse Da Nang", "255 Tran Phu, Hai Chau", "Da Nang", "Hai Chau")
            };

            foreach (var item in cinemas)
            {
                var cinema = await db.Cinemas.FirstOrDefaultAsync(x => x.CinemaName == item.Name);
                if (cinema == null)
                {
                    cinema = new Cinema
                    {
                        ChainId = chain.ChainId,
                        CinemaName = item.Name,
                        Address = item.Address,
                        City = item.City,
                        District = item.District,
                        Phone = "1900 1000",
                        Email = "support@cineverse.local",
                        IsActive = true
                    };
                    db.Cinemas.Add(cinema);
                    await db.SaveChangesAsync();
                }

                await EnsureHall(db, cinema.CinemaId, 1, "Hall 1", 6, 8);
                await EnsureHall(db, cinema.CinemaId, 2, "Hall 2", 8, 10);
            }
        }

        private static async Task SeedMovies(MySqlDbContext db)
        {
            var vn = await GetCountryId(db, "VN");
            var us = await GetCountryId(db, "US");
            var jp = await GetCountryId(db, "JP");
            var kr = await GetCountryId(db, "KR");

            await EnsureMovie(db, "Lat Mat 8", "Face Off 8", vn, 128, "NowShowing", "T13", "Action", "Comedy");
            await EnsureMovie(db, "Doraemon Movie 2026", "Doraemon Movie 2026", jp, 110, "NowShowing", "P", "Animation", "Adventure");
            await EnsureMovie(db, "Avengers: Secret Wars", "Avengers: Secret Wars", us, 150, "NowShowing", "T13", "Action", "Sci-Fi");
            await EnsureMovie(db, "Seoul Midnight", "Seoul Midnight", kr, 118, "NowShowing", "T16", "Drama", "Horror");
            await EnsureMovie(db, "Mua He Cua Em", "Your Summer", vn, 105, "ComingSoon", "P", "Romance", "Drama");
            await EnsureMovie(db, "Robot Dreams", "Robot Dreams", us, 102, "ComingSoon", "P", "Animation", "Comedy");
        }

        private static async Task SeedConcessions(MySqlDbContext db)
        {
            await EnsureConcessionCategory(db, 1, "Combo");
            await EnsureConcessionCategory(db, 2, "Popcorn");
            await EnsureConcessionCategory(db, 3, "Drink");
            await EnsureConcessionCategory(db, 4, "Snack");

            await EnsureConcessionItem(db, 1, "Combo Couple", "2 popcorn + 2 soft drinks", 149000);
            await EnsureConcessionItem(db, 1, "Combo Family", "2 large popcorn + 4 drinks", 249000);
            await EnsureConcessionItem(db, 2, "Popcorn Caramel", "Large caramel popcorn", 69000);
            await EnsureConcessionItem(db, 2, "Popcorn Cheese", "Large cheese popcorn", 75000);
            await EnsureConcessionItem(db, 3, "Coca Cola", "Large soft drink", 39000);
            await EnsureConcessionItem(db, 3, "Peach Tea", "Cold peach tea", 45000);
            await EnsureConcessionItem(db, 4, "Nachos", "Nachos with cheese sauce", 59000);
        }

        private static async Task SeedPromotions(MySqlDbContext db)
        {
            await EnsurePromotion(db, "WELCOME10", "10 percent discount for demo bookings", "percent", 10, 50000, 50000);
            await EnsurePromotion(db, "CINE50K", "50000 VND discount for orders from 200000 VND", "fixed", 50000, 200000, null);
        }

        private static async Task SeedTicketPrices(MySqlDbContext db)
        {
            var cinemaIds = await db.Cinemas.Select(x => x.CinemaId).ToListAsync();
            foreach (var cinemaId in cinemaIds)
            {
                await EnsureTicketPrice(db, cinemaId, 1, 1, 1, "all_day", 85000);
                await EnsureTicketPrice(db, cinemaId, 1, 2, 1, "all_day", 105000);
                await EnsureTicketPrice(db, cinemaId, 2, 1, 1, "all_day", 95000);
                await EnsureTicketPrice(db, cinemaId, 3, 1, 1, "all_day", 120000);
                await EnsureTicketPrice(db, cinemaId, 1, 1, 2, "all_day", 105000);
            }
        }

        private static async Task SeedShowtimes(MySqlDbContext db)
        {
            var movies = await db.CinemaMovies
                .Where(x => x.Status == "NowShowing")
                .OrderBy(x => x.MovieId)
                .ToListAsync();
            var halls = await db.CinemaHalls
                .Where(x => x.Status == "active")
                .OrderBy(x => x.HallId)
                .ToListAsync();

            if (movies.Count == 0 || halls.Count == 0)
            {
                return;
            }

            var hours = new[] { 9, 12, 15, 18, 21 };
            var startDate = DateTime.Today;
            for (var day = 0; day < 7; day++)
            {
                foreach (var hall in halls)
                {
                    for (var slot = 0; slot < hours.Length; slot++)
                    {
                        var movie = movies[(day + hall.HallId + slot) % movies.Count];
                        var start = startDate.AddDays(day).AddHours(hours[slot]);
                        if (await db.CinemaShowtimes.AnyAsync(x => x.MovieId == movie.MovieId && x.HallId == hall.HallId && x.StartTime == start))
                        {
                            continue;
                        }

                        db.CinemaShowtimes.Add(new CinemaShowtime
                        {
                            MovieId = movie.MovieId,
                            HallId = hall.HallId,
                            StartTime = start,
                            EndTime = start.AddMinutes(movie.DurationMins + 15),
                            LanguageType = slot % 2 == 0 ? "subtitled" : "dubbed",
                            IsSpecial = hall.HallTypeId == 3,
                            Status = "scheduled",
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                }
            }

            await db.SaveChangesAsync();
        }

        private static async Task SeedBookings(MySqlDbContext db)
        {
            var customer = await db.CinemaUsers.FirstOrDefaultAsync(x => x.Email == "customer@basecore.local");
            if (customer == null)
            {
                return;
            }

            var showtimes = await db.CinemaShowtimes
                .OrderBy(x => x.StartTime)
                .Take(6)
                .ToListAsync();

            if (showtimes.Count == 0)
            {
                return;
            }

            await EnsureBooking(
                db,
                "DEMO-BOOK-001",
                customer.UserId,
                showtimes[0],
                "confirmed",
                "success",
                DateTime.UtcNow.AddDays(-5),
                null,
                new[] { 90000m, 110000m },
                includeConcessions: true,
                usedTickets: 1);

            await EnsureBooking(
                db,
                "DEMO-BOOK-002",
                customer.UserId,
                showtimes[Math.Min(1, showtimes.Count - 1)],
                "pending",
                "pending",
                DateTime.UtcNow.AddHours(-2),
                null,
                new[] { 85000m, 85000m, 105000m },
                includeConcessions: false,
                usedTickets: 0);

            await EnsureBooking(
                db,
                "DEMO-BOOK-003",
                customer.UserId,
                showtimes[Math.Min(2, showtimes.Count - 1)],
                "cancelled",
                "refunded",
                DateTime.UtcNow.AddDays(-3),
                "Customer requested cancellation",
                new[] { 120000m },
                includeConcessions: true,
                usedTickets: 0);
        }

        private static async Task SeedReviews(MySqlDbContext db)
        {
            var users = await db.CinemaUsers
                .Where(x => x.RoleId == 1)
                .OrderBy(x => x.UserId)
                .Take(3)
                .ToListAsync();
            var movies = await db.CinemaMovies
                .Where(x => x.Status == "NowShowing")
                .OrderBy(x => x.MovieId)
                .Take(3)
                .ToListAsync();

            if (users.Count == 0 || movies.Count == 0)
            {
                return;
            }

            var comments = new[]
            {
                "Great pacing and comfortable seats.",
                "Good sound, easy booking flow.",
                "The movie was fun, combo price was reasonable."
            };

            for (var index = 0; index < movies.Count; index++)
            {
                var user = users[Math.Min(index, users.Count - 1)];
                var movie = movies[index];

                if (await db.CinemaReviews.AnyAsync(x => x.MovieId == movie.MovieId && x.UserId == user.UserId))
                {
                    continue;
                }

                db.CinemaReviews.Add(new CinemaReview
                {
                    MovieId = movie.MovieId,
                    UserId = user.UserId,
                    Rating = (byte)Math.Max(4, 5 - index),
                    Comment = comments[index],
                    IsVisible = index != 2,
                    CreatedAt = DateTime.UtcNow.AddDays(-index - 1)
                });
            }

            await db.SaveChangesAsync();
        }

        private static async Task SeedNotifications(MySqlDbContext db)
        {
            var customer = await db.CinemaUsers.FirstOrDefaultAsync(x => x.Email == "customer@basecore.local");
            var manager = await db.CinemaUsers.FirstOrDefaultAsync(x => x.Email == "manager@basecore.local");
            var admin = await db.CinemaUsers.FirstOrDefaultAsync(x => x.Email == "admin@basecore.local");

            if (customer != null)
            {
                await EnsureNotification(db, customer.UserId, "booking", "Booking confirmed", "Your demo booking has been confirmed.", "app", false);
                await EnsureNotification(db, customer.UserId, "promotion", "WELCOME10 is ready", "Use WELCOME10 for your next booking.", "email", true);
            }

            if (manager != null)
            {
                await EnsureNotification(db, manager.UserId, "system", "Today showtimes synced", "Demo showtimes are available for cinema operations.", "app", false);
            }

            if (admin != null)
            {
                await EnsureNotification(db, admin.UserId, "system", "Admin demo data loaded", "Movies, cinemas, bookings, promotions and reports have demo data.", "app", false);
            }
        }

        private static async Task SeedSeatLocks(MySqlDbContext db)
        {
            var user = await db.CinemaUsers.FirstOrDefaultAsync(x => x.Email == "lan.nguyen@basecore.local")
                ?? await db.CinemaUsers.FirstOrDefaultAsync(x => x.Email == "customer@basecore.local");
            var showtime = await db.CinemaShowtimes
                .Where(x => x.StartTime >= DateTime.Today)
                .OrderBy(x => x.StartTime)
                .FirstOrDefaultAsync();

            if (user == null || showtime == null)
            {
                return;
            }

            var seat = await db.CinemaSeats
                .Where(x => x.HallId == showtime.HallId)
                .OrderByDescending(x => x.RowLabel)
                .ThenBy(x => x.ColNumber)
                .FirstOrDefaultAsync();

            if (seat == null || await db.CinemaSeatLocks.AnyAsync(x => x.ShowtimeId == showtime.ShowtimeId && x.SeatId == seat.SeatId))
            {
                return;
            }

            db.CinemaSeatLocks.Add(new CinemaSeatLock
            {
                ShowtimeId = showtime.ShowtimeId,
                SeatId = seat.SeatId,
                UserId = user.UserId,
                SessionId = "DEMO-SESSION-001",
                LockedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15)
            });
            await db.SaveChangesAsync();
        }

        private static async Task EnsureBooking(
            MySqlDbContext db,
            string bookingCode,
            int userId,
            CinemaShowtime showtime,
            string status,
            string? paymentStatus,
            DateTime createdAt,
            string? cancelReason,
            IReadOnlyList<decimal> seatPrices,
            bool includeConcessions,
            int usedTickets)
        {
            if (await db.CinemaBookings.AnyAsync(x => x.BookingCode == bookingCode))
            {
                return;
            }

            var seats = await db.CinemaSeats
                .Where(x => x.HallId == showtime.HallId && x.IsActive)
                .OrderBy(x => x.RowLabel)
                .ThenBy(x => x.ColNumber)
                .Take(seatPrices.Count)
                .ToListAsync();

            if (seats.Count == 0)
            {
                return;
            }

            var item = includeConcessions
                ? await db.CinemaConcessionItems
                    .Where(x => x.IsAvailable)
                    .OrderBy(x => x.ItemId)
                    .FirstOrDefaultAsync()
                : null;
            var ticketTotal = seatPrices.Take(seats.Count).Sum();
            var concessionTotal = item?.Price ?? 0;
            var totalAmount = ticketTotal + concessionTotal;
            var discountAmount = status == "confirmed" ? 10000m : 0m;
            var finalAmount = Math.Max(0, totalAmount - discountAmount);
            var isCancelled = status == "cancelled";
            var isConfirmed = status == "confirmed" || status == "completed" || status == "paid";

            var booking = new CinemaBooking
            {
                UserId = userId,
                ShowtimeId = showtime.ShowtimeId,
                BookingCode = bookingCode,
                TotalAmount = totalAmount,
                DiscountAmount = discountAmount,
                FinalAmount = finalAmount,
                Status = status,
                BookingChannel = "web",
                CreatedAt = createdAt,
                ExpiresAt = status == "pending" ? DateTime.UtcNow.AddMinutes(20) : null,
                ConfirmedAt = isConfirmed ? createdAt.AddMinutes(5) : null,
                CancelledAt = isCancelled ? createdAt.AddHours(6) : null,
                CancelReason = isCancelled ? cancelReason : null,
                Notes = "Seeded demo booking"
            };

            db.CinemaBookings.Add(booking);
            await db.SaveChangesAsync();

            for (var index = 0; index < seats.Count; index++)
            {
                var seat = seats[index];
                var isUsed = index < usedTickets;
                db.CinemaTickets.Add(new CinemaTicket
                {
                    BookingId = booking.BookingId,
                    SeatId = seat.SeatId,
                    SeatTypeId = seat.SeatTypeId,
                    Price = seatPrices[Math.Min(index, seatPrices.Count - 1)],
                    QrCode = $"{bookingCode}-QR-{index + 1}",
                    IsUsed = isUsed,
                    UsedAt = isUsed ? DateTime.UtcNow.AddHours(-1) : null,
                    CheckedBy = isUsed ? userId : null
                });
            }

            if (item != null)
            {
                db.CinemaBookingConcessions.Add(new CinemaBookingConcession
                {
                    BookingId = booking.BookingId,
                    ItemId = item.ItemId,
                    Quantity = 1,
                    UnitPrice = item.Price,
                    Subtotal = item.Price
                });
            }

            if (!string.IsNullOrWhiteSpace(paymentStatus))
            {
                var methodId = await db.CinemaPaymentMethods
                    .OrderBy(x => x.MethodId)
                    .Select(x => x.MethodId)
                    .FirstOrDefaultAsync();

                if (methodId > 0)
                {
                    db.CinemaPayments.Add(new CinemaPayment
                    {
                        BookingId = booking.BookingId,
                        MethodId = methodId,
                        TransactionRef = $"{bookingCode}-TXN",
                        Amount = finalAmount,
                        Currency = "VND",
                        Status = paymentStatus,
                        GatewayResponse = "Seeded demo payment",
                        PaidAt = paymentStatus == "pending" ? null : createdAt.AddMinutes(6),
                        RefundAmount = paymentStatus == "refunded" ? finalAmount : null,
                        RefundedAt = paymentStatus == "refunded" ? createdAt.AddHours(7) : null
                    });
                }
            }

            await db.SaveChangesAsync();
        }

        private static async Task EnsureNotification(
            MySqlDbContext db,
            int userId,
            string type,
            string title,
            string message,
            string sentVia,
            bool isRead)
        {
            if (await db.CinemaNotifications.AnyAsync(x => x.UserId == userId && x.Title == title))
            {
                return;
            }

            db.CinemaNotifications.Add(new CinemaNotification
            {
                UserId = userId,
                Type = type,
                Title = title,
                Message = message,
                SentVia = sentVia,
                IsRead = isRead,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        private static async Task EnsureRole(MySqlDbContext db, byte id, string name, string description)
        {
            if (!await db.CinemaRoles.AnyAsync(x => x.RoleId == id || x.RoleName == name))
            {
                db.CinemaRoles.Add(new CinemaRole { RoleId = id, RoleName = name, Description = description });
                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsureHallType(MySqlDbContext db, byte id, string name, string description, decimal surchargePct)
        {
            if (!await db.CinemaHallTypes.AnyAsync(x => x.HallTypeId == id || x.TypeName == name))
            {
                db.CinemaHallTypes.Add(new CinemaHallType { HallTypeId = id, TypeName = name, Description = description, SurchargePct = surchargePct });
                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsureSeatType(MySqlDbContext db, byte id, string name, string description, decimal priceModifier)
        {
            if (!await db.CinemaSeatTypes.AnyAsync(x => x.SeatTypeId == id || x.TypeName == name))
            {
                db.CinemaSeatTypes.Add(new CinemaSeatType { SeatTypeId = id, TypeName = name, Description = description, PriceModifier = priceModifier });
                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsureDayType(MySqlDbContext db, byte id, string name, string description)
        {
            if (!await db.CinemaDayTypes.AnyAsync(x => x.DayTypeId == id || x.TypeName == name))
            {
                db.CinemaDayTypes.Add(new CinemaDayType { DayTypeId = id, TypeName = name, Description = description });
                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsureGenre(MySqlDbContext db, string name)
        {
            if (!await db.CinemaGenres.AnyAsync(x => x.GenreName == name))
            {
                db.CinemaGenres.Add(new CinemaGenre { GenreName = name });
                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsureCountry(MySqlDbContext db, string name, string code)
        {
            if (!await db.CinemaCountries.AnyAsync(x => x.CountryCode == code || x.CountryName == name))
            {
                db.CinemaCountries.Add(new CinemaCountry { CountryName = name, CountryCode = code });
                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsurePaymentMethod(MySqlDbContext db, byte id, string name, string provider)
        {
            if (!await db.CinemaPaymentMethods.AnyAsync(x => x.MethodId == id || x.MethodName == name))
            {
                db.CinemaPaymentMethods.Add(new CinemaPaymentMethod { MethodId = id, MethodName = name, Provider = provider, IsActive = true });
                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsureUser(MySqlDbContext db, byte roleId, string fullName, string email, string password, string phone)
        {
            var user = await db.CinemaUsers.FirstOrDefaultAsync(x => x.Email == email);
            if (user == null)
            {
                db.CinemaUsers.Add(new CinemaUser
                {
                    RoleId = roleId,
                    FullName = fullName,
                    Email = email,
                    Phone = phone,
                    PasswordHash = TokenHelper.HashPasswordForStorage(password),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
                return;
            }

            user.RoleId = roleId;
            user.IsActive = true;
            user.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        private static async Task EnsureHall(MySqlDbContext db, int cinemaId, byte hallTypeId, string name, byte rows, byte cols)
        {
            var hall = await db.CinemaHalls.FirstOrDefaultAsync(x => x.CinemaId == cinemaId && x.HallName == name);
            if (hall == null)
            {
                hall = new CinemaHall
                {
                    CinemaId = cinemaId,
                    HallTypeId = hallTypeId,
                    HallName = name,
                    TotalRows = rows,
                    TotalCols = cols,
                    TotalSeats = (short)(rows * cols),
                    Status = "active"
                };
                db.CinemaHalls.Add(hall);
                await db.SaveChangesAsync();
            }

            await EnsureSeats(db, hall, rows, cols);
        }

        private static async Task EnsureSeats(MySqlDbContext db, CinemaHall hall, byte rows, byte cols)
        {
            if (await db.CinemaSeats.AnyAsync(x => x.HallId == hall.HallId))
            {
                return;
            }

            for (var row = 1; row <= rows; row++)
            {
                var label = RowLabel(row);
                var seatTypeId = row == rows ? (byte)3 : row >= rows - 1 ? (byte)2 : (byte)1;
                for (var col = 1; col <= cols; col++)
                {
                    db.CinemaSeats.Add(new CinemaSeat
                    {
                        HallId = hall.HallId,
                        SeatTypeId = seatTypeId,
                        RowLabel = label,
                        ColNumber = (byte)col,
                        SeatCode = $"{label}{col}",
                        IsActive = true
                    });
                }
            }

            await db.SaveChangesAsync();
        }

        private static async Task EnsureMovie(MySqlDbContext db, string title, string titleEn, int? countryId, short duration, string status, string ageRating, params string[] genres)
        {
            var movie = await db.CinemaMovies.FirstOrDefaultAsync(x => x.Title == title);
            if (movie == null)
            {
                movie = new CinemaMovie
                {
                    Title = title,
                    TitleEn = titleEn,
                    CountryId = countryId,
                    DurationMins = duration,
                    ReleaseDate = status == "NowShowing" ? DateTime.Today.AddDays(-14) : DateTime.Today.AddDays(21),
                    EndDate = DateTime.Today.AddDays(60),
                    AgeRating = ageRating,
                    Status = status,
                    Synopsis = $"{title} is part of the CineVerse demo catalog.",
                    Director = "Demo Director",
                    CastMembers = "Demo Cast",
                    Language = countryId.HasValue ? "Original" : "Vietnamese",
                    Subtitle = "Vietnamese",
                    ImdbRating = status == "NowShowing" ? 7.8m : 7.2m,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                db.CinemaMovies.Add(movie);
                await db.SaveChangesAsync();
            }
            else
            {
                movie.Status = status;
                movie.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }

            foreach (var genreName in genres)
            {
                var genre = await db.CinemaGenres.FirstOrDefaultAsync(x => x.GenreName == genreName);
                if (genre != null && !await db.CinemaMovieGenres.AnyAsync(x => x.MovieId == movie.MovieId && x.GenreId == genre.GenreId))
                {
                    db.CinemaMovieGenres.Add(new CinemaMovieGenre { MovieId = movie.MovieId, GenreId = genre.GenreId });
                }
            }

            await db.SaveChangesAsync();
        }

        private static async Task EnsureConcessionCategory(MySqlDbContext db, byte id, string name)
        {
            if (!await db.CinemaConcessionCategories.AnyAsync(x => x.CatId == id || x.CatName == name))
            {
                db.CinemaConcessionCategories.Add(new CinemaConcessionCategory { CatId = id, CatName = name });
                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsureConcessionItem(MySqlDbContext db, byte categoryId, string name, string description, decimal price)
        {
            if (!await db.CinemaConcessionItems.AnyAsync(x => x.ItemName == name))
            {
                db.CinemaConcessionItems.Add(new CinemaConcessionItem
                {
                    CatId = categoryId,
                    ItemName = name,
                    Description = description,
                    Price = price,
                    IsAvailable = true
                });
                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsurePromotion(MySqlDbContext db, string code, string description, string type, decimal value, decimal minOrder, decimal? maxDiscount)
        {
            if (!await db.CinemaPromotions.AnyAsync(x => x.PromoCode == code))
            {
                db.CinemaPromotions.Add(new CinemaPromotion
                {
                    PromoCode = code,
                    Description = description,
                    DiscountType = type,
                    DiscountValue = value,
                    MinOrderAmt = minOrder,
                    MaxDiscount = maxDiscount,
                    UsageLimit = 1000,
                    PerUserLimit = 3,
                    ValidFrom = DateTime.UtcNow.AddDays(-7),
                    ValidTo = DateTime.UtcNow.AddDays(90),
                    IsActive = true
                });
                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsureTicketPrice(MySqlDbContext db, int cinemaId, byte hallTypeId, byte seatTypeId, byte dayTypeId, string timeSlot, decimal basePrice)
        {
            if (!await db.CinemaTicketPrices.AnyAsync(x =>
                    x.CinemaId == cinemaId &&
                    x.HallTypeId == hallTypeId &&
                    x.SeatTypeId == seatTypeId &&
                    x.DayTypeId == dayTypeId &&
                    x.TimeSlot == timeSlot))
            {
                db.CinemaTicketPrices.Add(new CinemaTicketPrice
                {
                    CinemaId = cinemaId,
                    HallTypeId = hallTypeId,
                    SeatTypeId = seatTypeId,
                    DayTypeId = dayTypeId,
                    TimeSlot = timeSlot,
                    BasePrice = basePrice,
                    EffectiveFrom = DateTime.Today.AddDays(-30)
                });
                await db.SaveChangesAsync();
            }
        }

        private static async Task<int?> GetCountryId(MySqlDbContext db, string code)
        {
            return await db.CinemaCountries
                .Where(x => x.CountryCode == code)
                .Select(x => (int?)x.CountryId)
                .FirstOrDefaultAsync();
        }

        private static string RowLabel(int rowNumber)
        {
            var label = "";
            while (rowNumber > 0)
            {
                rowNumber--;
                label = (char)('A' + rowNumber % 26) + label;
                rowNumber /= 26;
            }

            return label;
        }

        private sealed record CinemaSeed(string Name, string Address, string City, string District);
    }
}
