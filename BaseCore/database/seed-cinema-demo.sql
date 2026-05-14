SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.movies', N'U') IS NULL
BEGIN
    THROW 50000, 'Cinema tables were not found. Run EF migrations first, then run this seed script.', 1;
END;

BEGIN TRANSACTION;

MERGE dbo.roles AS target
USING (VALUES
    (CAST(1 AS tinyint), N'Customer', N'Customer account'),
    (CAST(2 AS tinyint), N'Admin', N'System administrator'),
    (CAST(3 AS tinyint), N'Cinema Manager', N'Cinema operations manager'),
    (CAST(4 AS tinyint), N'Staff', N'Cinema staff')
) AS source(role_id, role_name, description)
ON target.role_id = source.role_id
WHEN MATCHED THEN
    UPDATE SET role_name = source.role_name, description = source.description
WHEN NOT MATCHED THEN
    INSERT (role_id, role_name, description)
    VALUES (source.role_id, source.role_name, source.description);

MERGE dbo.hall_types AS target
USING (VALUES
    (CAST(1 AS tinyint), N'Standard', N'2D standard hall', CAST(0 AS decimal(5,2))),
    (CAST(2 AS tinyint), N'VIP', N'Premium hall', CAST(20 AS decimal(5,2))),
    (CAST(3 AS tinyint), N'IMAX', N'Large format hall', CAST(35 AS decimal(5,2)))
) AS source(hall_type_id, type_name, description, surcharge_pct)
ON target.hall_type_id = source.hall_type_id
WHEN MATCHED THEN
    UPDATE SET type_name = source.type_name, description = source.description, surcharge_pct = source.surcharge_pct
WHEN NOT MATCHED THEN
    INSERT (hall_type_id, type_name, description, surcharge_pct)
    VALUES (source.hall_type_id, source.type_name, source.description, source.surcharge_pct);

MERGE dbo.seat_types AS target
USING (VALUES
    (CAST(1 AS tinyint), N'Standard', N'Standard seat', CAST(0 AS decimal(8,2))),
    (CAST(2 AS tinyint), N'VIP', N'VIP seat', CAST(20000 AS decimal(8,2))),
    (CAST(3 AS tinyint), N'Couple', N'Couple seat', CAST(40000 AS decimal(8,2)))
) AS source(seat_type_id, type_name, description, price_modifier)
ON target.seat_type_id = source.seat_type_id
WHEN MATCHED THEN
    UPDATE SET type_name = source.type_name, description = source.description, price_modifier = source.price_modifier
WHEN NOT MATCHED THEN
    INSERT (seat_type_id, type_name, description, price_modifier)
    VALUES (source.seat_type_id, source.type_name, source.description, source.price_modifier);

MERGE dbo.day_types AS target
USING (VALUES
    (CAST(1 AS tinyint), N'Weekday', N'Monday to Thursday'),
    (CAST(2 AS tinyint), N'Weekend', N'Friday to Sunday'),
    (CAST(3 AS tinyint), N'Holiday', N'Public holiday')
) AS source(day_type_id, type_name, description)
ON target.day_type_id = source.day_type_id
WHEN MATCHED THEN
    UPDATE SET type_name = source.type_name, description = source.description
WHEN NOT MATCHED THEN
    INSERT (day_type_id, type_name, description)
    VALUES (source.day_type_id, source.type_name, source.description);

MERGE dbo.payment_methods AS target
USING (VALUES
    (CAST(1 AS tinyint), N'Cash', N'Counter', NULL, CAST(1 AS bit)),
    (CAST(2 AS tinyint), N'VNPay', N'VNPay', NULL, CAST(1 AS bit)),
    (CAST(3 AS tinyint), N'MoMo', N'MoMo', NULL, CAST(1 AS bit))
) AS source(method_id, method_name, provider, logo_url, is_active)
ON target.method_id = source.method_id
WHEN MATCHED THEN
    UPDATE SET method_name = source.method_name, provider = source.provider, logo_url = source.logo_url, is_active = source.is_active
WHEN NOT MATCHED THEN
    INSERT (method_id, method_name, provider, logo_url, is_active)
    VALUES (source.method_id, source.method_name, source.provider, source.logo_url, source.is_active);

MERGE dbo.concession_categories AS target
USING (VALUES
    (CAST(1 AS tinyint), N'Popcorn'),
    (CAST(2 AS tinyint), N'Drink'),
    (CAST(3 AS tinyint), N'Combo')
) AS source(cat_id, cat_name)
ON target.cat_id = source.cat_id
WHEN MATCHED THEN
    UPDATE SET cat_name = source.cat_name
WHEN NOT MATCHED THEN
    INSERT (cat_id, cat_name)
    VALUES (source.cat_id, source.cat_name);

IF NOT EXISTS (SELECT 1 FROM dbo.countries WHERE country_code = N'VN')
    INSERT dbo.countries (country_name, country_code) VALUES (N'Viet Nam', N'VN');
IF NOT EXISTS (SELECT 1 FROM dbo.countries WHERE country_code = N'US')
    INSERT dbo.countries (country_name, country_code) VALUES (N'United States', N'US');
IF NOT EXISTS (SELECT 1 FROM dbo.countries WHERE country_code = N'KR')
    INSERT dbo.countries (country_name, country_code) VALUES (N'Korea', N'KR');
IF NOT EXISTS (SELECT 1 FROM dbo.countries WHERE country_code = N'JP')
    INSERT dbo.countries (country_name, country_code) VALUES (N'Japan', N'JP');

IF NOT EXISTS (SELECT 1 FROM dbo.genres WHERE genre_name = N'Action')
    INSERT dbo.genres (genre_name) VALUES (N'Action');
IF NOT EXISTS (SELECT 1 FROM dbo.genres WHERE genre_name = N'Drama')
    INSERT dbo.genres (genre_name) VALUES (N'Drama');
IF NOT EXISTS (SELECT 1 FROM dbo.genres WHERE genre_name = N'Comedy')
    INSERT dbo.genres (genre_name) VALUES (N'Comedy');
IF NOT EXISTS (SELECT 1 FROM dbo.genres WHERE genre_name = N'Animation')
    INSERT dbo.genres (genre_name) VALUES (N'Animation');
IF NOT EXISTS (SELECT 1 FROM dbo.genres WHERE genre_name = N'Horror')
    INSERT dbo.genres (genre_name) VALUES (N'Horror');
IF NOT EXISTS (SELECT 1 FROM dbo.genres WHERE genre_name = N'Sci-Fi')
    INSERT dbo.genres (genre_name) VALUES (N'Sci-Fi');
IF NOT EXISTS (SELECT 1 FROM dbo.genres WHERE genre_name = N'Romance')
    INSERT dbo.genres (genre_name) VALUES (N'Romance');

DECLARE @ChainId int;
SELECT @ChainId = chain_id FROM dbo.cinema_chains WHERE chain_name = N'BaseCore Cinema';
IF @ChainId IS NULL
BEGIN
    INSERT dbo.cinema_chains (chain_name, logo_url, website)
    VALUES (N'BaseCore Cinema', NULL, N'https://basecore-cinema.local');
    SET @ChainId = SCOPE_IDENTITY();
END;

DECLARE @CinemaDongKhoi int, @CinemaLandmark int, @CinemaHaDong int, @CinemaDaNang int;

IF NOT EXISTS (SELECT 1 FROM dbo.cinemas WHERE cinema_name = N'BaseCore Dong Khoi')
    INSERT dbo.cinemas (chain_id, cinema_name, address, city, district, phone, email, latitude, longitude, map_url, image_url, is_active)
    VALUES (@ChainId, N'BaseCore Dong Khoi', N'72 Le Thanh Ton', N'Ho Chi Minh', N'District 1', N'02838220001', N'dongkhoi@basecore.local', 10.7769000, 106.7009000, NULL, NULL, 1);
SELECT @CinemaDongKhoi = cinema_id FROM dbo.cinemas WHERE cinema_name = N'BaseCore Dong Khoi';

IF NOT EXISTS (SELECT 1 FROM dbo.cinemas WHERE cinema_name = N'BaseCore Landmark 81')
    INSERT dbo.cinemas (chain_id, cinema_name, address, city, district, phone, email, latitude, longitude, map_url, image_url, is_active)
    VALUES (@ChainId, N'BaseCore Landmark 81', N'720A Dien Bien Phu', N'Ho Chi Minh', N'Binh Thanh', N'02838220002', N'landmark@basecore.local', 10.7948000, 106.7219000, NULL, NULL, 1);
SELECT @CinemaLandmark = cinema_id FROM dbo.cinemas WHERE cinema_name = N'BaseCore Landmark 81';

IF NOT EXISTS (SELECT 1 FROM dbo.cinemas WHERE cinema_name = N'BaseCore Aeon Ha Dong')
    INSERT dbo.cinemas (chain_id, cinema_name, address, city, district, phone, email, latitude, longitude, map_url, image_url, is_active)
    VALUES (@ChainId, N'BaseCore Aeon Ha Dong', N'Duong Ngo Thi Nham', N'Ha Noi', N'Ha Dong', N'02433550001', N'hadong@basecore.local', 20.9911000, 105.7705000, NULL, NULL, 1);
SELECT @CinemaHaDong = cinema_id FROM dbo.cinemas WHERE cinema_name = N'BaseCore Aeon Ha Dong';

IF NOT EXISTS (SELECT 1 FROM dbo.cinemas WHERE cinema_name = N'BaseCore Lotte Da Nang')
    INSERT dbo.cinemas (chain_id, cinema_name, address, city, district, phone, email, latitude, longitude, map_url, image_url, is_active)
    VALUES (@ChainId, N'BaseCore Lotte Da Nang', N'6 Nai Nam', N'Da Nang', N'Hai Chau', N'02363660001', N'danang@basecore.local', 16.0414000, 108.2233000, NULL, NULL, 1);
SELECT @CinemaDaNang = cinema_id FROM dbo.cinemas WHERE cinema_name = N'BaseCore Lotte Da Nang';

IF NOT EXISTS (SELECT 1 FROM dbo.halls WHERE cinema_id = @CinemaDongKhoi AND hall_name = N'Hall 01')
    INSERT dbo.halls (cinema_id, hall_type_id, hall_name, total_rows, total_cols, total_seats, status)
    VALUES (@CinemaDongKhoi, 1, N'Hall 01', 6, 8, 48, N'active');
IF NOT EXISTS (SELECT 1 FROM dbo.halls WHERE cinema_id = @CinemaDongKhoi AND hall_name = N'Hall VIP')
    INSERT dbo.halls (cinema_id, hall_type_id, hall_name, total_rows, total_cols, total_seats, status)
    VALUES (@CinemaDongKhoi, 2, N'Hall VIP', 5, 8, 40, N'showing');
IF NOT EXISTS (SELECT 1 FROM dbo.halls WHERE cinema_id = @CinemaLandmark AND hall_name = N'IMAX 01')
    INSERT dbo.halls (cinema_id, hall_type_id, hall_name, total_rows, total_cols, total_seats, status)
    VALUES (@CinemaLandmark, 3, N'IMAX 01', 7, 10, 70, N'active');
IF NOT EXISTS (SELECT 1 FROM dbo.halls WHERE cinema_id = @CinemaHaDong AND hall_name = N'Hall 02')
    INSERT dbo.halls (cinema_id, hall_type_id, hall_name, total_rows, total_cols, total_seats, status)
    VALUES (@CinemaHaDong, 1, N'Hall 02', 6, 8, 48, N'maintenance');
IF NOT EXISTS (SELECT 1 FROM dbo.halls WHERE cinema_id = @CinemaDaNang AND hall_name = N'Hall 03')
    INSERT dbo.halls (cinema_id, hall_type_id, hall_name, total_rows, total_cols, total_seats, status)
    VALUES (@CinemaDaNang, 1, N'Hall 03', 6, 8, 48, N'active');

DECLARE @HallId int, @Rows int, @Cols int, @RowNo int, @ColNo int, @RowLabel nchar(1), @SeatTypeId tinyint, @SeatCode nvarchar(20);
DECLARE hall_cursor CURSOR LOCAL FAST_FORWARD FOR
    SELECT hall_id, total_rows, total_cols
    FROM dbo.halls
    WHERE cinema_id IN (@CinemaDongKhoi, @CinemaLandmark, @CinemaHaDong, @CinemaDaNang);

OPEN hall_cursor;
FETCH NEXT FROM hall_cursor INTO @HallId, @Rows, @Cols;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.seats WHERE hall_id = @HallId)
    BEGIN
        SET @RowNo = 1;
        WHILE @RowNo <= @Rows
        BEGIN
            SET @ColNo = 1;
            SET @RowLabel = NCHAR(64 + @RowNo);
            WHILE @ColNo <= @Cols
            BEGIN
                SET @SeatTypeId = CASE WHEN @RowNo = @Rows THEN 3 WHEN @RowNo >= @Rows - 1 THEN 2 ELSE 1 END;
                SET @SeatCode = CONCAT(@RowLabel, @ColNo);
                INSERT dbo.seats (hall_id, seat_type_id, row_label, col_number, seat_code, is_active)
                VALUES (@HallId, @SeatTypeId, @RowLabel, @ColNo, @SeatCode, 1);
                SET @ColNo += 1;
            END;
            SET @RowNo += 1;
        END;
    END;
    FETCH NEXT FROM hall_cursor INTO @HallId, @Rows, @Cols;
END;
CLOSE hall_cursor;
DEALLOCATE hall_cursor;

DECLARE @CountryVN int = (SELECT country_id FROM dbo.countries WHERE country_code = N'VN');
DECLARE @CountryUS int = (SELECT country_id FROM dbo.countries WHERE country_code = N'US');
DECLARE @CountryKR int = (SELECT country_id FROM dbo.countries WHERE country_code = N'KR');
DECLARE @CountryJP int = (SELECT country_id FROM dbo.countries WHERE country_code = N'JP');

IF NOT EXISTS (SELECT 1 FROM dbo.movies WHERE title = N'Sai Gon Neon')
    INSERT dbo.movies (title, title_en, country_id, duration_mins, release_date, end_date, age_rating, status, synopsis, director, cast_members, language, subtitle, poster_url, banner_url, trailer_url, imdb_rating, created_at, updated_at)
    VALUES (N'Sai Gon Neon', N'Sai Gon Neon', @CountryVN, 118, DATEADD(day, -15, GETDATE()), DATEADD(day, 45, GETDATE()), N'T13', N'now_showing', N'A young courier discovers a city-wide conspiracy over one long night.', N'Minh Tran', N'An Nguyen, Bao Pham', N'Vietnamese', N'English', N'https://picsum.photos/seed/saigon-neon/420/620', N'https://picsum.photos/seed/saigon-neon-banner/1200/500', NULL, 7.8, GETUTCDATE(), GETUTCDATE());
IF NOT EXISTS (SELECT 1 FROM dbo.movies WHERE title = N'Orbit Seven')
    INSERT dbo.movies (title, title_en, country_id, duration_mins, release_date, end_date, age_rating, status, synopsis, director, cast_members, language, subtitle, poster_url, banner_url, trailer_url, imdb_rating, created_at, updated_at)
    VALUES (N'Orbit Seven', N'Orbit Seven', @CountryUS, 132, DATEADD(day, -7, GETDATE()), DATEADD(day, 60, GETDATE()), N'T16', N'now_showing', N'A rescue crew races against time after a station loses contact with Earth.', N'Laura King', N'Noah Reed, Maya Chen', N'English', N'Vietnamese', N'https://picsum.photos/seed/orbit-seven/420/620', N'https://picsum.photos/seed/orbit-seven-banner/1200/500', NULL, 8.1, GETUTCDATE(), GETUTCDATE());
IF NOT EXISTS (SELECT 1 FROM dbo.movies WHERE title = N'Laughing Friday')
    INSERT dbo.movies (title, title_en, country_id, duration_mins, release_date, end_date, age_rating, status, synopsis, director, cast_members, language, subtitle, poster_url, banner_url, trailer_url, imdb_rating, created_at, updated_at)
    VALUES (N'Laughing Friday', N'Laughing Friday', @CountryVN, 96, DATEADD(day, -20, GETDATE()), DATEADD(day, 35, GETDATE()), N'P', N'now_showing', N'Office friends plan a small prank that turns into a citywide mess.', N'Hoang Le', N'Tu Nguyen, Linh Do', N'Vietnamese', NULL, N'https://picsum.photos/seed/laughing-friday/420/620', N'https://picsum.photos/seed/laughing-friday-banner/1200/500', NULL, 7.2, GETUTCDATE(), GETUTCDATE());
IF NOT EXISTS (SELECT 1 FROM dbo.movies WHERE title = N'Midnight Station')
    INSERT dbo.movies (title, title_en, country_id, duration_mins, release_date, end_date, age_rating, status, synopsis, director, cast_members, language, subtitle, poster_url, banner_url, trailer_url, imdb_rating, created_at, updated_at)
    VALUES (N'Midnight Station', N'Midnight Station', @CountryKR, 105, DATEADD(day, -3, GETDATE()), DATEADD(day, 40, GETDATE()), N'T18', N'now_showing', N'A last train becomes the scene of a mystery nobody can leave.', N'Kim Jae', N'Han Soo, Park Min', N'Korean', N'Vietnamese', N'https://picsum.photos/seed/midnight-station/420/620', N'https://picsum.photos/seed/midnight-station-banner/1200/500', NULL, 7.5, GETUTCDATE(), GETUTCDATE());
IF NOT EXISTS (SELECT 1 FROM dbo.movies WHERE title = N'Cloud Garden')
    INSERT dbo.movies (title, title_en, country_id, duration_mins, release_date, end_date, age_rating, status, synopsis, director, cast_members, language, subtitle, poster_url, banner_url, trailer_url, imdb_rating, created_at, updated_at)
    VALUES (N'Cloud Garden', N'Cloud Garden', @CountryJP, 101, DATEADD(day, 5, GETDATE()), DATEADD(day, 80, GETDATE()), N'P', N'coming_soon', N'An animated journey through a floating garden above the sea.', N'Aki Sato', N'Yui Mori, Ken Ito', N'Japanese', N'Vietnamese', N'https://picsum.photos/seed/cloud-garden/420/620', N'https://picsum.photos/seed/cloud-garden-banner/1200/500', NULL, 8.0, GETUTCDATE(), GETUTCDATE());
IF NOT EXISTS (SELECT 1 FROM dbo.movies WHERE title = N'Love by the River')
    INSERT dbo.movies (title, title_en, country_id, duration_mins, release_date, end_date, age_rating, status, synopsis, director, cast_members, language, subtitle, poster_url, banner_url, trailer_url, imdb_rating, created_at, updated_at)
    VALUES (N'Love by the River', N'Love by the River', @CountryVN, 110, DATEADD(day, -10, GETDATE()), DATEADD(day, 50, GETDATE()), N'T13', N'now_showing', N'Two musicians meet again after ten years in a riverside town.', N'Lan Pham', N'Mai Tran, Quoc Anh', N'Vietnamese', N'English', N'https://picsum.photos/seed/love-river/420/620', N'https://picsum.photos/seed/love-river-banner/1200/500', NULL, 7.4, GETUTCDATE(), GETUTCDATE());

DECLARE @GenreAction int = (SELECT genre_id FROM dbo.genres WHERE genre_name = N'Action');
DECLARE @GenreDrama int = (SELECT genre_id FROM dbo.genres WHERE genre_name = N'Drama');
DECLARE @GenreComedy int = (SELECT genre_id FROM dbo.genres WHERE genre_name = N'Comedy');
DECLARE @GenreAnimation int = (SELECT genre_id FROM dbo.genres WHERE genre_name = N'Animation');
DECLARE @GenreHorror int = (SELECT genre_id FROM dbo.genres WHERE genre_name = N'Horror');
DECLARE @GenreSciFi int = (SELECT genre_id FROM dbo.genres WHERE genre_name = N'Sci-Fi');
DECLARE @GenreRomance int = (SELECT genre_id FROM dbo.genres WHERE genre_name = N'Romance');

INSERT dbo.movie_genres (movie_id, genre_id)
SELECT m.movie_id, v.genre_id
FROM dbo.movies m
CROSS APPLY (VALUES
    (CASE WHEN m.title = N'Sai Gon Neon' THEN @GenreAction END),
    (CASE WHEN m.title = N'Sai Gon Neon' THEN @GenreDrama END),
    (CASE WHEN m.title = N'Orbit Seven' THEN @GenreSciFi END),
    (CASE WHEN m.title = N'Orbit Seven' THEN @GenreAction END),
    (CASE WHEN m.title = N'Laughing Friday' THEN @GenreComedy END),
    (CASE WHEN m.title = N'Midnight Station' THEN @GenreHorror END),
    (CASE WHEN m.title = N'Midnight Station' THEN @GenreDrama END),
    (CASE WHEN m.title = N'Cloud Garden' THEN @GenreAnimation END),
    (CASE WHEN m.title = N'Love by the River' THEN @GenreRomance END),
    (CASE WHEN m.title = N'Love by the River' THEN @GenreDrama END)
) v(genre_id)
WHERE m.title IN (N'Sai Gon Neon', N'Orbit Seven', N'Laughing Friday', N'Midnight Station', N'Cloud Garden', N'Love by the River')
  AND v.genre_id IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.movie_genres mg WHERE mg.movie_id = m.movie_id AND mg.genre_id = v.genre_id);

DECLARE @Today date = CONVERT(date, GETDATE());
DECLARE @Tomorrow date = DATEADD(day, 1, @Today);
DECLARE @HallDongKhoi01 int = (SELECT hall_id FROM dbo.halls WHERE cinema_id = @CinemaDongKhoi AND hall_name = N'Hall 01');
DECLARE @HallDongKhoiVip int = (SELECT hall_id FROM dbo.halls WHERE cinema_id = @CinemaDongKhoi AND hall_name = N'Hall VIP');
DECLARE @HallLandmarkImax int = (SELECT hall_id FROM dbo.halls WHERE cinema_id = @CinemaLandmark AND hall_name = N'IMAX 01');
DECLARE @HallHaDong02 int = (SELECT hall_id FROM dbo.halls WHERE cinema_id = @CinemaHaDong AND hall_name = N'Hall 02');
DECLARE @HallDaNang03 int = (SELECT hall_id FROM dbo.halls WHERE cinema_id = @CinemaDaNang AND hall_name = N'Hall 03');
DECLARE @MovieSaigon int = (SELECT movie_id FROM dbo.movies WHERE title = N'Sai Gon Neon');
DECLARE @MovieOrbit int = (SELECT movie_id FROM dbo.movies WHERE title = N'Orbit Seven');
DECLARE @MovieFriday int = (SELECT movie_id FROM dbo.movies WHERE title = N'Laughing Friday');
DECLARE @MovieMidnight int = (SELECT movie_id FROM dbo.movies WHERE title = N'Midnight Station');
DECLARE @MovieCloud int = (SELECT movie_id FROM dbo.movies WHERE title = N'Cloud Garden');
DECLARE @MovieLove int = (SELECT movie_id FROM dbo.movies WHERE title = N'Love by the River');

DECLARE @Showtimes TABLE (movie_id int, hall_id int, start_time datetime2, duration_mins int, language_type nvarchar(30), is_special bit, status nvarchar(30));
INSERT @Showtimes (movie_id, hall_id, start_time, duration_mins, language_type, is_special, status)
VALUES
    (@MovieSaigon, @HallDongKhoi01, DATEADD(hour, 9, CAST(@Today AS datetime2)), 118, N'subtitled', 0, N'scheduled'),
    (@MovieFriday, @HallDongKhoi01, DATEADD(hour, 12, CAST(@Today AS datetime2)), 96, N'voiceover', 0, N'scheduled'),
    (@MovieOrbit, @HallDongKhoiVip, DATEADD(hour, 14, CAST(@Today AS datetime2)), 132, N'subtitled', 1, N'scheduled'),
    (@MovieMidnight, @HallDongKhoiVip, DATEADD(hour, 20, CAST(@Today AS datetime2)), 105, N'subtitled', 0, N'scheduled'),
    (@MovieOrbit, @HallLandmarkImax, DATEADD(hour, 10, CAST(@Today AS datetime2)), 132, N'subtitled', 1, N'scheduled'),
    (@MovieSaigon, @HallLandmarkImax, DATEADD(hour, 18, CAST(@Today AS datetime2)), 118, N'subtitled', 0, N'scheduled'),
    (@MovieLove, @HallDaNang03, DATEADD(hour, 15, CAST(@Today AS datetime2)), 110, N'subtitled', 0, N'scheduled'),
    (@MovieFriday, @HallDaNang03, DATEADD(hour, 19, CAST(@Today AS datetime2)), 96, N'voiceover', 0, N'scheduled'),
    (@MovieCloud, @HallDongKhoi01, DATEADD(hour, 10, CAST(@Tomorrow AS datetime2)), 101, N'subtitled', 0, N'scheduled'),
    (@MovieMidnight, @HallLandmarkImax, DATEADD(hour, 21, CAST(@Tomorrow AS datetime2)), 105, N'subtitled', 0, N'scheduled');

INSERT dbo.showtimes (movie_id, hall_id, start_time, end_time, language_type, is_special, status, created_at)
SELECT s.movie_id, s.hall_id, s.start_time, DATEADD(minute, s.duration_mins + 20, s.start_time), s.language_type, s.is_special, s.status, GETUTCDATE()
FROM @Showtimes s
WHERE s.movie_id IS NOT NULL
  AND s.hall_id IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.showtimes st WHERE st.hall_id = s.hall_id AND st.start_time = s.start_time);

INSERT dbo.ticket_prices (cinema_id, hall_type_id, seat_type_id, day_type_id, time_slot, base_price, effective_from, effective_to)
SELECT c.cinema_id, ht.hall_type_id, st.seat_type_id, dt.day_type_id, slot.time_slot,
       CAST(slot.price + st.price_modifier + CASE WHEN ht.hall_type_id = 2 THEN 15000 WHEN ht.hall_type_id = 3 THEN 30000 ELSE 0 END AS decimal(10,2)),
       DATEADD(day, -30, CAST(@Today AS datetime2)),
       NULL
FROM dbo.cinemas c
CROSS JOIN dbo.hall_types ht
CROSS JOIN dbo.seat_types st
CROSS JOIN dbo.day_types dt
CROSS APPLY (VALUES
    (N'morning', CAST(65000 AS decimal(10,2))),
    (N'afternoon', CAST(75000 AS decimal(10,2))),
    (N'evening', CAST(90000 AS decimal(10,2)))
) slot(time_slot, price)
WHERE c.cinema_id IN (@CinemaDongKhoi, @CinemaLandmark, @CinemaHaDong, @CinemaDaNang)
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.ticket_prices p
      WHERE p.cinema_id = c.cinema_id
        AND p.hall_type_id = ht.hall_type_id
        AND p.seat_type_id = st.seat_type_id
        AND p.day_type_id = dt.day_type_id
        AND p.time_slot = slot.time_slot
  );

IF NOT EXISTS (SELECT 1 FROM dbo.concession_items WHERE item_name = N'Sweet Popcorn M')
    INSERT dbo.concession_items (cat_id, item_name, description, price, image_url, is_available)
    VALUES (1, N'Sweet Popcorn M', N'Medium sweet popcorn', 55000, NULL, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.concession_items WHERE item_name = N'Coca Cola L')
    INSERT dbo.concession_items (cat_id, item_name, description, price, image_url, is_available)
    VALUES (2, N'Coca Cola L', N'Large soft drink', 35000, NULL, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.concession_items WHERE item_name = N'Couple Combo')
    INSERT dbo.concession_items (cat_id, item_name, description, price, image_url, is_available)
    VALUES (3, N'Couple Combo', N'Popcorn and two drinks', 129000, NULL, 1);

MERGE dbo.users AS target
USING (VALUES
    (CAST(2 AS tinyint), N'Quang Minh Admin', N'admin@basecore.local', N'0901000001', N'JAvlGPq9JyTdtvBO6x2llnRI1+gxwIyPqCKAn3THIKk=', N'male'),
    (CAST(3 AS tinyint), N'Quang Minh Manager', N'quanggminhh@basecore.local', N'0901000002', N'hmSFeWz6jXwM9xEWQCBbgwdkM1R1d1EdgfgDCumezqU=', N'male'),
    (CAST(3 AS tinyint), N'Cinema Manager', N'manager@basecore.local', N'0901000003', N'hmSFeWz6jXwM9xEWQCBbgwdkM1R1d1EdgfgDCumezqU=', N'female'),
    (CAST(4 AS tinyint), N'Cinema Staff', N'staff@basecore.local', N'0901000004', N'EBdue3sk0xes/PjSBkz9LyThVPe1qWYDB31e+BPWprY=', N'female'),
    (CAST(1 AS tinyint), N'Demo Customer', N'customer@basecore.local', N'0901000005', N'sEHArrNbsPpKpmjKWpILWQGW/a+aAOuFLJt/TRI8xtY=', N'male')
) AS source(role_id, full_name, email, phone, password_hash, gender)
ON target.email = source.email
WHEN MATCHED THEN
    UPDATE SET role_id = source.role_id, full_name = source.full_name, phone = source.phone, password_hash = source.password_hash, gender = source.gender, is_active = 1, updated_at = GETUTCDATE()
WHEN NOT MATCHED THEN
    INSERT (role_id, full_name, email, phone, password_hash, avatar_url, date_of_birth, gender, is_active, created_at, updated_at)
    VALUES (source.role_id, source.full_name, source.email, source.phone, source.password_hash, NULL, NULL, source.gender, 1, GETUTCDATE(), GETUTCDATE());

DECLARE @CustomerId int = (SELECT user_id FROM dbo.users WHERE email = N'customer@basecore.local');
DECLARE @SampleShowtimeId int = (
    SELECT TOP 1 showtime_id
    FROM dbo.showtimes
    WHERE start_time >= CAST(@Today AS datetime2)
    ORDER BY start_time
);
DECLARE @BookingId int;

IF @CustomerId IS NOT NULL AND @SampleShowtimeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.bookings WHERE booking_code = N'DEMO-BOOKING-001')
BEGIN
    INSERT dbo.bookings (user_id, showtime_id, booking_code, total_amount, discount_amount, final_amount, status, booking_channel, created_at, expires_at, confirmed_at, cancelled_at, cancel_reason, notes)
    VALUES (@CustomerId, @SampleShowtimeId, N'DEMO-BOOKING-001', 180000, 0, 180000, N'confirmed', N'web', GETUTCDATE(), NULL, GETUTCDATE(), NULL, NULL, N'Demo booking');
    SET @BookingId = SCOPE_IDENTITY();

    INSERT dbo.payments (booking_id, method_id, transaction_ref, amount, currency, status, gateway_response, paid_at, refund_amount, refunded_at)
    VALUES (@BookingId, 2, N'DEMO-TXN-001', 180000, N'VND', N'paid', N'Demo payment', GETUTCDATE(), NULL, NULL);

    INSERT dbo.tickets (booking_id, seat_id, seat_type_id, price, qr_code, is_used, used_at, checked_by)
    SELECT TOP 2 @BookingId, seat_id, seat_type_id, 90000, CONCAT(N'DEMO-QR-', seat_id), 0, NULL, NULL
    FROM dbo.seats
    WHERE hall_id = (SELECT hall_id FROM dbo.showtimes WHERE showtime_id = @SampleShowtimeId)
    ORDER BY row_label, col_number;
END;

COMMIT TRANSACTION;

SELECT
    (SELECT COUNT(*) FROM dbo.movies) AS movies,
    (SELECT COUNT(*) FROM dbo.cinemas WHERE is_active = 1) AS active_cinemas,
    (SELECT COUNT(*) FROM dbo.showtimes WHERE start_time >= CAST(CONVERT(date, GETDATE()) AS datetime2) AND start_time < DATEADD(day, 1, CAST(CONVERT(date, GETDATE()) AS datetime2))) AS today_showtimes,
    (SELECT COUNT(*) FROM dbo.users WHERE is_active = 1) AS active_users,
    (SELECT COUNT(*) FROM dbo.ticket_prices) AS ticket_prices;
