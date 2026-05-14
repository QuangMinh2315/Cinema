import React, { useEffect, useMemo, useState } from 'react';
import { cinemaApi, cinemaLookupApi, movieApi, showtimeApi, ticketPriceApi } from '../services/api';

const today = new Date().toISOString().substring(0, 10);

const emptyHallForm = {
    cinemaId: '',
    hallTypeId: '',
    hallName: '',
    totalRows: 5,
    totalCols: 6,
    totalSeats: 30,
    status: 'active',
};

const emptyShowtimeForm = {
    movieId: '',
    hallId: '',
    startTime: '',
    endTime: '',
    languageType: 'subtitled',
    isSpecial: false,
    status: 'scheduled',
};

const emptyPriceForm = {
    cinemaId: '',
    hallTypeId: '',
    seatTypeId: '',
    dayTypeId: '',
    timeSlot: 'all_day',
    basePrice: 90000,
};

const getItems = (data) => data?.items || data?.data || data || [];
const toDateTimeInput = (value) => (value ? String(value).replace(' ', 'T').substring(0, 16) : '');
const formatDateTime = (value) => (value ? new Date(value).toLocaleString('vi-VN') : '-');
const formatCurrency = (value) => Number(value || 0).toLocaleString('vi-VN') + ' đ';
const getDateOnly = (value) => (value ? String(value).substring(0, 10) : '');
const isDateInRange = (value, startDate, endDate) => {
    const date = getDateOnly(value);
    if (!date) return false;

    const fromDate = startDate && endDate && startDate > endDate ? endDate : startDate;
    const toDate = startDate && endDate && startDate > endDate ? startDate : endDate;

    if (fromDate && date < fromDate) return false;
    if (toDate && date > toDate) return false;
    return true;
};
const formatScheduleDateTime = (value) => {
    if (!value) return '-';

    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '-';

    const time = date.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' });
    const day = date.toLocaleDateString('vi-VN', {
        weekday: 'long',
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
    });

    return `${time} - ${day.charAt(0).toUpperCase()}${day.slice(1)}`;
};
const hallStatusOptions = [
    { value: 'active', label: 'Bình thường' },
    { value: 'showing', label: 'Đang chiếu' },
    { value: 'maintenance', label: 'Đang bảo trì' },
    { value: 'inactive', label: 'Ngừng dùng' },
];
const getHallStatusLabel = (status) => hallStatusOptions.find((item) => item.value === status)?.label || status || '-';
const normalizeText = (value) => (value || '')
    .toString()
    .trim()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[đĐ]/g, (char) => (char === 'Đ' ? 'D' : 'd'))
    .toLowerCase();
const normalizeCode = (value) => normalizeText(value).replace(/[\s-]+/g, '_');
const lookupLabelMaps = {
    hall: {
        standard: 'Tiêu chuẩn',
        tieu_chuan: 'Tiêu chuẩn',
        vip: 'VIP',
        imax: 'IMAX',
    },
    seat: {
        standard: 'Ghế thường',
        thuong: 'Ghế thường',
        ghe_thuong: 'Ghế thường',
        vip: 'Ghế VIP',
        ghe_vip: 'Ghế VIP',
        couple: 'Ghế đôi',
        doi: 'Ghế đôi',
        ghe_doi: 'Ghế đôi',
    },
    day: {
        weekday: 'Ngày thường',
        ngay_thuong: 'Ngày thường',
        weekend: 'Cuối tuần',
        cuoi_tuan: 'Cuối tuần',
        holiday: 'Ngày lễ',
        ngay_le: 'Ngày lễ',
    },
};
const timeSlotOptions = [
    { value: 'all_day', label: 'Cả ngày' },
    { value: 'morning', label: 'Buổi sáng' },
    { value: 'afternoon', label: 'Buổi chiều' },
    { value: 'evening', label: 'Buổi tối' },
    { value: 'holiday', label: 'Ngày lễ' },
];
const timeSlotLabelMap = timeSlotOptions.reduce((labels, option) => ({
    ...labels,
    [option.value]: option.label,
}), {});
const getLookupName = (item) => item?.typeName || item?.hallTypeName || item?.seatTypeName || item?.dayTypeName || '';
const getLookupLabel = (item, type) => {
    const rawName = typeof item === 'string' ? item : getLookupName(item);
    return lookupLabelMaps[type]?.[normalizeCode(rawName)] || rawName || '-';
};
const getTimeSlotLabel = (value) => timeSlotLabelMap[normalizeCode(value)] || value || '-';
const getSeatTypeName = (seatTypes, seatTypeId) => {
    const seatType = seatTypes.find((type) => Number(type.seatTypeId) === Number(seatTypeId));
    return seatType ? getLookupLabel(seatType, 'seat') : 'Ghế thường';
};
const getDefaultSeatTypeId = (seatTypes) => {
    const standardSeatType = seatTypes.find((type) => {
        const name = normalizeText(type.typeName || type.seatTypeName);
        return name.includes('standard') || name.includes('thuong') || name.includes('normal');
    });

    return standardSeatType?.seatTypeId || seatTypes[0]?.seatTypeId || 1;
};
const getSeatStyle = (seatTypes, seatTypeId) => {
    const name = normalizeText(getSeatTypeName(seatTypes, seatTypeId));

    if (name.includes('vip')) {
        return { backgroundColor: '#ffc107', borderColor: '#d39e00', color: '#212529' };
    }

    if (name.includes('doi') || name.includes('couple')) {
        return { backgroundColor: '#6f42c1', borderColor: '#59359a', color: '#fff' };
    }

    return { backgroundColor: '#f8f9fa', borderColor: '#adb5bd', color: '#343a40' };
};
const toRowLabel = (rowNumber) => {
    let label = '';
    let current = rowNumber;

    while (current > 0) {
        current -= 1;
        label = String.fromCharCode(65 + (current % 26)) + label;
        current = Math.floor(current / 26);
    }

    return label;
};
const createSeatLayout = (rows, cols, defaultSeatTypeId, currentSeats = []) => {
    const safeRows = Math.min(Math.max(Number(rows) || 1, 1), 25);
    const safeCols = Math.min(Math.max(Number(cols) || 1, 1), 15);
    const existingByCode = new Map(currentSeats.map((seat) => [seat.seatCode, seat]));
    const seats = [];

    for (let row = 1; row <= safeRows; row += 1) {
        const rowLabel = toRowLabel(row);

        for (let col = 1; col <= safeCols; col += 1) {
            const seatCode = `${rowLabel}${col}`;
            const existingSeat = existingByCode.get(seatCode);
            seats.push({
                seatId: existingSeat?.seatId,
                hallId: existingSeat?.hallId,
                seatTypeId: existingSeat?.seatTypeId || defaultSeatTypeId,
                rowLabel,
                colNumber: col,
                seatCode,
                isActive: existingSeat?.isActive ?? true,
            });
        }
    }

    return seats;
};
const groupSeatsByRow = (seats) => seats.reduce((rows, seat) => {
    const row = rows.find((item) => item.label === seat.rowLabel);
    if (row) {
        row.seats.push(seat);
    } else {
        rows.push({ label: seat.rowLabel, seats: [seat] });
    }

    return rows;
}, []);

const getShowtimeId = (item) => item.showtime?.showtimeId || item.showtimeId;
const getHallId = (item) => item.hall?.hallId || item.hallId;
const getMovieId = (item) => item.movie?.movieId || item.movieId;
const getCinemaId = (item) => item.cinema?.cinemaId || item.cinemaId;
const getPrice = (item) => item.price || item;

const CinemaManager = ({ section = 'showtimes' }) => {
    const [cinemas, setCinemas] = useState([]);
    const [halls, setHalls] = useState([]);
    const [movies, setMovies] = useState([]);
    const [lookups, setLookups] = useState({ hallTypes: [], seatTypes: [], dayTypes: [] });
    const [showtimes, setShowtimes] = useState([]);
    const [ticketPrices, setTicketPrices] = useState([]);
    const [selectedCinemaId, setSelectedCinemaId] = useState('');
    const [selectedHallId, setSelectedHallId] = useState('');
    const [selectedDate, setSelectedDate] = useState(today);
    const [selectedEndDate, setSelectedEndDate] = useState(today);
    const [loading, setLoading] = useState(true);
    const [loadingSeats, setLoadingSeats] = useState(false);
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState('');
    const [showShowtimeModal, setShowShowtimeModal] = useState(false);
    const [showPriceModal, setShowPriceModal] = useState(false);
    const [editingHallId, setEditingHallId] = useState(null);
    const [editingShowtimeId, setEditingShowtimeId] = useState(null);
    const [editingPriceId, setEditingPriceId] = useState(null);
    const [hallForm, setHallForm] = useState(emptyHallForm);
    const [showtimeForm, setShowtimeForm] = useState(emptyShowtimeForm);
    const [priceForm, setPriceForm] = useState(emptyPriceForm);
    const [hallSeats, setHallSeats] = useState([]);
    const [selectedSeatTypeId, setSelectedSeatTypeId] = useState('');

    const selectedCinema = useMemo(
        () => cinemas.find((cinema) => String(cinema.cinemaId) === String(selectedCinemaId)),
        [cinemas, selectedCinemaId]
    );
    const selectedHall = useMemo(
        () => halls.find((hall) => String(hall.hallId) === String(selectedHallId)),
        [halls, selectedHallId]
    );
    const selectedPriceCinema = useMemo(
        () => cinemas.find((cinema) => String(cinema.cinemaId) === String(priceForm.cinemaId)),
        [cinemas, priceForm.cinemaId]
    );
    const groupedHallSeats = useMemo(() => groupSeatsByRow(hallSeats), [hallSeats]);

    useEffect(() => {
        loadBaseData();
    }, []);

    useEffect(() => {
        if (selectedCinemaId) {
            loadHalls(selectedCinemaId);
            setHallForm((current) => ({ ...current, cinemaId: selectedCinemaId }));
            setPriceForm((current) => ({ ...current, cinemaId: selectedCinemaId }));
        } else {
            setHalls([]);
        }
    }, [selectedCinemaId]);

    useEffect(() => {
        if (section !== 'halls' || !selectedHall) return;

        editHall(selectedHall);
        loadHallSeats(selectedHall.hallId);
    }, [section, selectedHallId, selectedHall]);

    useEffect(() => {
        if (section === 'showtimes') {
            loadShowtimes();
        } else if (section === 'ticket-prices') {
            loadTicketPrices();
        } else {
            setLoading(false);
        }
    }, [section, selectedCinemaId, selectedDate, selectedEndDate]);

    const loadBaseData = async () => {
        setLoading(true);
        setError('');
        try {
            const [cinemaRes, movieRes, lookupRes] = await Promise.all([
                cinemaApi.getAll(),
                movieApi.getAll({ page: 1, pageSize: 500 }),
                cinemaLookupApi.getAll(),
            ]);

            const cinemaItems = getItems(cinemaRes.data);
            const movieItems = getItems(movieRes.data).filter((movie) => movie.status !== 'ended');
            const lookupData = lookupRes.data || {};
            const seatTypes = lookupData.seatTypes || [];
            const firstCinemaId = cinemaItems[0]?.cinemaId || '';
            const firstHallTypeId = lookupData.hallTypes?.[0]?.hallTypeId || '';
            const firstSeatTypeId = getDefaultSeatTypeId(seatTypes);
            const firstDayTypeId = lookupData.dayTypes?.[0]?.dayTypeId || '';

            setCinemas(cinemaItems);
            setMovies(movieItems);
            setLookups({
                hallTypes: lookupData.hallTypes || [],
                seatTypes,
                dayTypes: lookupData.dayTypes || [],
            });
            setSelectedSeatTypeId(firstSeatTypeId);
            setSelectedCinemaId(firstCinemaId);
            setHallForm({ ...emptyHallForm, cinemaId: firstCinemaId, hallTypeId: firstHallTypeId });
            setPriceForm({
                ...emptyPriceForm,
                cinemaId: firstCinemaId,
                hallTypeId: firstHallTypeId,
                seatTypeId: firstSeatTypeId,
                dayTypeId: firstDayTypeId,
            });
        } catch (err) {
            setError('Không tải được dữ liệu quản lý rạp');
            setLoading(false);
        }
    };

    const loadHalls = async (cinemaId = selectedCinemaId, preferredHallId = null) => {
        if (!cinemaId) {
            setHalls([]);
            setSelectedHallId('');
            return;
        }

        try {
            const response = await cinemaApi.getHalls(cinemaId);
            const hallItems = getItems(response.data);
            const nextHallId = preferredHallId && hallItems.some((hall) => String(hall.hallId) === String(preferredHallId))
                ? preferredHallId
                : hallItems.some((hall) => String(hall.hallId) === String(selectedHallId))
                    ? selectedHallId
                    : hallItems[0]?.hallId || '';

            setHalls(hallItems);
            if (section === 'halls') {
                setSelectedHallId(nextHallId);
                if (!nextHallId) {
                    setEditingHallId(null);
                    setHallForm({
                        ...emptyHallForm,
                        cinemaId,
                        hallTypeId: lookups.hallTypes[0]?.hallTypeId || '',
                    });
                    setHallSeats(createSeatLayout(
                        emptyHallForm.totalRows,
                        emptyHallForm.totalCols,
                        getDefaultSeatTypeId(lookups.seatTypes)
                    ));
                }
            }
            setShowtimeForm((current) => ({
                ...current,
                hallId: hallItems.some((hall) => String(hall.hallId) === String(current.hallId)) ? current.hallId : '',
            }));
        } catch (err) {
            setHalls([]);
            setSelectedHallId('');
            setError('Không tải được danh sách phòng chiếu');
        }
    };

    const loadHallSeats = async (hallId) => {
        const hall = halls.find((item) => String(item.hallId) === String(hallId));
        const rows = hall?.totalRows || hallForm.totalRows;
        const cols = hall?.totalCols || hallForm.totalCols;
        const defaultSeatTypeId = getDefaultSeatTypeId(lookups.seatTypes);

        if (!hallId) {
            setHallSeats(createSeatLayout(rows, cols, defaultSeatTypeId));
            return;
        }

        setLoadingSeats(true);
        try {
            const response = await cinemaApi.getHallSeats(hallId);
            const seats = getItems(response.data);
            setHallSeats(seats.length
                ? seats
                : createSeatLayout(rows, cols, defaultSeatTypeId));
        } catch (err) {
            setHallSeats(createSeatLayout(rows, cols, defaultSeatTypeId));
            setError('Không tải được sơ đồ ghế');
        } finally {
            setLoadingSeats(false);
        }
    };

    const loadShowtimes = async () => {
        setLoading(true);
        setError('');
        try {
            const response = await showtimeApi.getAll({
                cinemaId: selectedCinemaId || undefined,
                date: selectedDate && selectedDate === selectedEndDate ? selectedDate : undefined,
            });
            const items = getItems(response.data);
            setShowtimes(items.filter((item) => isDateInRange((item.showtime || item).startTime, selectedDate, selectedEndDate)));
        } catch (err) {
            setError('Không tải được lịch chiếu');
        } finally {
            setLoading(false);
        }
    };

    const loadTicketPrices = async () => {
        setLoading(true);
        setError('');
        try {
            const response = await ticketPriceApi.getAll({ cinemaId: selectedCinemaId || undefined });
            setTicketPrices(getItems(response.data));
        } catch (err) {
            setError('Không tải được bảng giá vé');
        } finally {
            setLoading(false);
        }
    };

    const resetHallForm = () => {
        setEditingHallId(null);
        setHallForm({
            ...emptyHallForm,
            cinemaId: selectedCinemaId,
            hallTypeId: lookups.hallTypes[0]?.hallTypeId || '',
        });
        setSelectedHallId('');
        setHallSeats(createSeatLayout(
            emptyHallForm.totalRows,
            emptyHallForm.totalCols,
            getDefaultSeatTypeId(lookups.seatTypes)
        ));
    };

    const startCreateHall = () => {
        resetHallForm();
    };

    const cancelHallChanges = () => {
        if (selectedHall) {
            editHall(selectedHall);
            loadHallSeats(selectedHall.hallId);
        } else {
            resetHallForm();
        }
    };

    const updateHallSize = (field, value) => {
        const maxValue = field === 'totalRows' ? 25 : 15;
        const numericValue = Math.min(Math.max(Number(value) || 1, 1), maxValue);
        const nextRows = field === 'totalRows' ? numericValue : Number(hallForm.totalRows) || 1;
        const nextCols = field === 'totalCols' ? numericValue : Number(hallForm.totalCols) || 1;

        setHallForm({
            ...hallForm,
            [field]: numericValue,
            totalSeats: nextRows * nextCols,
        });
        setHallSeats(createSeatLayout(
            nextRows,
            nextCols,
            getDefaultSeatTypeId(lookups.seatTypes),
            hallSeats
        ));
    };

    const changeSeatType = (seatCode) => {
        if (!selectedSeatTypeId) return;

        setHallSeats((current) => current.map((seat) => (
            seat.seatCode === seatCode
                ? { ...seat, seatTypeId: Number(selectedSeatTypeId) }
                : seat
        )));
    };

    const saveHallSeatLayout = async (hallId, seats) => {
        if (!hallId || seats.length === 0) return '';

        try {
            await cinemaApi.updateHallSeats(hallId, seats);
            return '';
        } catch (err) {
            if (err.response?.status === 404 || err.response?.status === 405) {
                return 'Đã lưu phòng chiếu. API cần restart để lưu sơ đồ ghế xuống database.';
            }

            return err.response?.data?.message || 'Đã lưu phòng chiếu nhưng chưa lưu được sơ đồ ghế xuống database.';
        }
    };

    const resetShowtimeForm = () => {
        setEditingShowtimeId(null);
        setShowtimeForm(emptyShowtimeForm);
    };

    const openCreateShowtimeModal = async () => {
        resetShowtimeForm();
        try {
            const response = await movieApi.getAll({ page: 1, pageSize: 500 });
            setMovies(getItems(response.data).filter((movie) => movie.status !== 'ended'));
        } catch (err) {
            setError('Không tải được danh sách phim mới nhất');
        }
        setShowShowtimeModal(true);
    };

    const closeShowtimeModal = () => {
        setShowShowtimeModal(false);
        resetShowtimeForm();
    };

    const resetPriceForm = () => {
        setEditingPriceId(null);
        setPriceForm({
            ...emptyPriceForm,
            cinemaId: selectedCinemaId,
            hallTypeId: lookups.hallTypes[0]?.hallTypeId || '',
            seatTypeId: lookups.seatTypes[0]?.seatTypeId || '',
            dayTypeId: lookups.dayTypes[0]?.dayTypeId || '',
        });
    };

    const openCreatePriceModal = () => {
        resetPriceForm();
        setShowPriceModal(true);
    };

    const closePriceModal = () => {
        setShowPriceModal(false);
        resetPriceForm();
    };

    const submitHall = async (e) => {
        e.preventDefault();
        setSaving(true);
        setError('');
        try {
            const seatPayload = (hallSeats.length
                ? hallSeats
                : createSeatLayout(hallForm.totalRows, hallForm.totalCols, getDefaultSeatTypeId(lookups.seatTypes))
            ).map((seat) => ({
                seatTypeId: Number(seat.seatTypeId),
                rowLabel: seat.rowLabel,
                colNumber: Number(seat.colNumber),
                seatCode: seat.seatCode,
                isActive: seat.isActive ?? true,
            }));
            const payload = {
                hallTypeId: Number(hallForm.hallTypeId),
                hallName: hallForm.hallName,
                totalRows: Number(hallForm.totalRows),
                totalCols: Number(hallForm.totalCols),
                totalSeats: seatPayload.length,
                status: hallForm.status,
            };
            let savedHallId = editingHallId;

            if (editingHallId) {
                await cinemaApi.updateHall(editingHallId, payload);
            } else {
                const response = await cinemaApi.createHall(hallForm.cinemaId, payload);
                savedHallId = response.data?.hallId || response.data?.HallId || response.data?.id || response.data?.Id;
            }

            const seatSaveMessage = await saveHallSeatLayout(savedHallId, seatPayload);

            await loadHalls(hallForm.cinemaId, savedHallId);
            if (savedHallId) {
                setSelectedHallId(savedHallId);
            }
            if (seatSaveMessage) {
                setError(seatSaveMessage);
                setHallSeats(seatPayload.map((seat) => ({ ...seat, hallId: savedHallId })));
            }
        } catch (err) {
            setError(err.response?.data?.message || 'Lưu phòng chiếu thất bại');
        } finally {
            setSaving(false);
        }
    };

    const editHall = (hall) => {
        setEditingHallId(hall.hallId);
        setSelectedHallId(hall.hallId);
        setHallForm({
            cinemaId: selectedCinemaId,
            hallTypeId: hall.hallTypeId || '',
            hallName: hall.hallName || '',
            totalRows: hall.totalRows || 8,
            totalCols: hall.totalCols || 12,
            totalSeats: hall.totalSeats || 96,
            status: hall.status || 'active',
        });
    };

    const deleteHall = async (hall) => {
        if (!window.confirm(`Xóa phòng "${hall.hallName}"?`)) return;
        setError('');
        try {
            await cinemaApi.deleteHall(hall.hallId);
            await loadHalls(selectedCinemaId);
        } catch (err) {
            setError(err.response?.data?.message || 'Xóa phòng chiếu thất bại');
        }
    };

    const submitShowtime = async (e) => {
        e.preventDefault();
        setSaving(true);
        setError('');
        try {
            const payload = {
                movieId: Number(showtimeForm.movieId),
                hallId: Number(showtimeForm.hallId),
                startTime: showtimeForm.startTime,
                endTime: showtimeForm.endTime,
                languageType: showtimeForm.languageType,
                isSpecial: showtimeForm.isSpecial,
                status: showtimeForm.status,
            };

            if (editingShowtimeId) {
                await showtimeApi.update(editingShowtimeId, payload);
            } else {
                await showtimeApi.create(payload);
            }

            closeShowtimeModal();
            await loadShowtimes();
        } catch (err) {
            setError(err.response?.data?.message || 'Lưu lịch chiếu thất bại');
        } finally {
            setSaving(false);
        }
    };

    const editShowtime = async (item) => {
        const cinemaId = getCinemaId(item);
        if (cinemaId && String(cinemaId) !== String(selectedCinemaId)) {
            setSelectedCinemaId(cinemaId);
            await loadHalls(cinemaId);
        }

        const showtime = item.showtime || item;
        setEditingShowtimeId(getShowtimeId(item));
        setShowtimeForm({
            movieId: getMovieId(item) || '',
            hallId: getHallId(item) || '',
            startTime: toDateTimeInput(showtime.startTime),
            endTime: toDateTimeInput(showtime.endTime),
            languageType: showtime.languageType || 'subtitled',
            isSpecial: Boolean(showtime.isSpecial),
            status: showtime.status || 'scheduled',
        });
        setShowShowtimeModal(true);
    };

    const deleteShowtime = async (item) => {
        if (!window.confirm('Xóa lịch chiếu này?')) return;
        setError('');
        try {
            await showtimeApi.delete(getShowtimeId(item));
            await loadShowtimes();
        } catch (err) {
            setError(err.response?.data?.message || 'Xóa lịch chiếu thất bại');
        }
    };

    const submitTicketPrice = async (e) => {
        e.preventDefault();
        setSaving(true);
        setError('');
        try {
            const payload = {
                cinemaId: Number(priceForm.cinemaId),
                hallTypeId: Number(priceForm.hallTypeId),
                seatTypeId: Number(priceForm.seatTypeId),
                dayTypeId: Number(priceForm.dayTypeId),
                timeSlot: priceForm.timeSlot,
                basePrice: Number(priceForm.basePrice),
            };

            if (editingPriceId) {
                await ticketPriceApi.update(editingPriceId, payload);
            } else {
                await ticketPriceApi.create(payload);
            }

            resetPriceForm();
            setShowPriceModal(false);
            await loadTicketPrices();
        } catch (err) {
            setError(err.response?.data?.message || 'Lưu giá vé thất bại');
        } finally {
            setSaving(false);
        }
    };

    const editTicketPrice = (item) => {
        const price = getPrice(item);
        setEditingPriceId(price.priceId);
        setPriceForm({
            cinemaId: price.cinemaId || '',
            hallTypeId: price.hallTypeId || '',
            seatTypeId: price.seatTypeId || '',
            dayTypeId: price.dayTypeId || '',
            timeSlot: price.timeSlot || 'all_day',
            basePrice: price.basePrice || 0,
        });
        setShowPriceModal(true);
    };

    const deleteTicketPrice = async (item) => {
        const price = getPrice(item);
        if (!window.confirm('Xóa cấu hình giá vé này?')) return;
        setError('');
        try {
            await ticketPriceApi.delete(price.priceId);
            await loadTicketPrices();
        } catch (err) {
            setError(err.response?.data?.message || 'Xóa giá vé thất bại');
        }
    };

    const renderCinemaFilter = () => (
        <select className="form-control mr-2 mb-2" value={selectedCinemaId} onChange={(e) => setSelectedCinemaId(e.target.value)}>
            <option value="">Tất cả rạp</option>
            {cinemas.map((cinema) => (
                <option key={cinema.cinemaId} value={cinema.cinemaId}>{cinema.cinemaName}</option>
            ))}
        </select>
    );

    const renderShowtimes = () => (
        <>
            <div className="card">
                <div className="card-body">
                    <div className="d-flex flex-wrap align-items-end justify-content-between">
                        <form className="form-inline mb-2" onSubmit={(e) => { e.preventDefault(); loadShowtimes(); }}>
                            <div className="mr-2 mb-2">
                                <label className="d-block mb-1">Rạp</label>
                                {renderCinemaFilter()}
                            </div>
                            <div className="mr-2 mb-2">
                                <label className="d-block mb-1">Từ ngày</label>
                                <input type="date" className="form-control" value={selectedDate} onChange={(e) => setSelectedDate(e.target.value)} />
                            </div>
                            <div className="mr-2 mb-2">
                                <label className="d-block mb-1">Đến ngày</label>
                                <input type="date" className="form-control" value={selectedEndDate} onChange={(e) => setSelectedEndDate(e.target.value)} />
                            </div>
                            <button className="btn btn-primary mb-2" type="submit"><i className="fas fa-filter"></i> Lọc</button>
                        </form>
                        <button className="btn btn-primary mb-2" type="button" onClick={openCreateShowtimeModal}>
                            <i className="fas fa-plus"></i> Thêm lịch chiếu
                        </button>
                    </div>
                </div>
            </div>

            <div className="card">
                <div className="card-header">
                    <h3 className="card-title mb-0"><i className="fas fa-table mr-2"></i>Danh sách lịch chiếu</h3>
                </div>
                <div className="card-body">
                    {loading ? (
                        <div className="text-center py-5"><div className="spinner-border text-primary"></div></div>
                    ) : (
                        <div className="table-responsive">
                            <table className="table table-bordered table-striped">
                                <thead>
                                    <tr>
                                        <th>Giờ bắt đầu</th>
                                        <th>Giờ kết thúc</th>
                                        <th>Phim</th>
                                        <th>Phòng chiếu</th>
                                        <th style={{ width: '105px' }}>Thao tác</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {showtimes.length === 0 ? (
                                        <tr><td colSpan="5" className="text-center">Chưa có lịch chiếu</td></tr>
                                    ) : showtimes.map((item) => {
                                        const showtime = item.showtime || item;
                                        return (
                                            <tr key={getShowtimeId(item)}>
                                                <td>{formatScheduleDateTime(showtime.startTime)}</td>
                                                <td>{formatScheduleDateTime(showtime.endTime)}</td>
                                                <td>{item.movie?.title || item.movieTitle || '-'}</td>
                                                <td>
                                                    <strong>{item.hall?.hallName || item.hallName || '-'}</strong>
                                                    <div className="text-muted small">{item.cinema?.cinemaName || item.cinemaName || ''}</div>
                                                </td>
                                                <td className="text-center">
                                                    <button className="btn btn-sm btn-info mr-1" type="button" onClick={() => editShowtime(item)}>
                                                        <i className="fas fa-edit"></i>
                                                    </button>
                                                    <button className="btn btn-sm btn-danger" type="button" onClick={() => deleteShowtime(item)}>
                                                        <i className="fas fa-trash"></i>
                                                    </button>
                                                </td>
                                            </tr>
                                        );
                                    })}
                                </tbody>
                            </table>
                        </div>
                    )}
                </div>
            </div>

            {showShowtimeModal && (
                <div className="modal d-block" tabIndex="-1" role="dialog">
                    <div className="modal-dialog modal-lg" role="document">
                        <div className="modal-content">
                            <form onSubmit={submitShowtime}>
                                <div className="modal-header">
                                    <h5 className="modal-title">{editingShowtimeId ? 'Cập nhật lịch chiếu' : 'Thêm lịch chiếu'}</h5>
                                    <button type="button" className="close" onClick={closeShowtimeModal}>&times;</button>
                                </div>
                                <div className="modal-body">
                                    <div className="row">
                                        <div className="col-md-6 form-group">
                                            <label>Phim</label>
                                            <select className="form-control" value={showtimeForm.movieId} onChange={(e) => setShowtimeForm({ ...showtimeForm, movieId: e.target.value })} required>
                                                <option value="">Chọn phim</option>
                                                {movies.map((movie) => <option key={movie.movieId} value={movie.movieId}>{movie.title}</option>)}
                                            </select>
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Rạp</label>
                                            <select className="form-control" value={selectedCinemaId} onChange={(e) => setSelectedCinemaId(e.target.value)} required>
                                                <option value="">Chọn rạp</option>
                                                {cinemas.map((cinema) => <option key={cinema.cinemaId} value={cinema.cinemaId}>{cinema.cinemaName}</option>)}
                                            </select>
                                            <small className="text-muted">{selectedCinema?.address || ''}</small>
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Phòng chiếu</label>
                                            <select className="form-control" value={showtimeForm.hallId} onChange={(e) => setShowtimeForm({ ...showtimeForm, hallId: e.target.value })} required>
                                                <option value="">Chọn phòng</option>
                                                {halls.map((hall) => <option key={hall.hallId} value={hall.hallId}>{hall.hallName} - {hall.status}</option>)}
                                            </select>
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Trạng thái</label>
                                            <select className="form-control" value={showtimeForm.status} onChange={(e) => setShowtimeForm({ ...showtimeForm, status: e.target.value })}>
                                                <option value="scheduled">Đã lên lịch</option>
                                                <option value="showing">Đang chiếu</option>
                                                <option value="finished">Đã chiếu</option>
                                                <option value="cancelled">Đã hủy</option>
                                            </select>
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Giờ bắt đầu</label>
                                            <input type="datetime-local" className="form-control" value={showtimeForm.startTime} onChange={(e) => setShowtimeForm({ ...showtimeForm, startTime: e.target.value })} required />
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Giờ kết thúc</label>
                                            <input type="datetime-local" className="form-control" value={showtimeForm.endTime} onChange={(e) => setShowtimeForm({ ...showtimeForm, endTime: e.target.value })} required />
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Ngôn ngữ</label>
                                            <select className="form-control" value={showtimeForm.languageType} onChange={(e) => setShowtimeForm({ ...showtimeForm, languageType: e.target.value })}>
                                                <option value="subtitled">Phụ đề</option>
                                                <option value="voiceover">Lồng tiếng</option>
                                                <option value="original">Nguyên bản</option>
                                            </select>
                                        </div>
                                        <div className="col-md-6 form-group d-flex align-items-end">
                                            <div className="form-check">
                                                <input id="isSpecial" type="checkbox" className="form-check-input" checked={showtimeForm.isSpecial} onChange={(e) => setShowtimeForm({ ...showtimeForm, isSpecial: e.target.checked })} />
                                                <label className="form-check-label" htmlFor="isSpecial">Suất đặc biệt</label>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                                <div className="modal-footer">
                                    <button type="button" className="btn btn-secondary" onClick={closeShowtimeModal}>Đóng</button>
                                    <button className="btn btn-primary" type="submit" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu'}</button>
                                </div>
                            </form>
                        </div>
                    </div>
                </div>
            )}
            {showShowtimeModal && <div className="modal-backdrop fade show"></div>}
        </>
    );

    const renderHalls = () => (
        <div className="card">
            <div className="card-body">
                <div className="d-flex flex-wrap justify-content-between align-items-end mb-3">
                    <div className="form-inline">
                        <select
                            className="form-control mr-2 mb-2"
                            value={selectedCinemaId}
                            onChange={(e) => setSelectedCinemaId(e.target.value)}
                        >
                            <option value="">Chọn rạp</option>
                            {cinemas.map((cinema) => (
                                <option key={cinema.cinemaId} value={cinema.cinemaId}>{cinema.cinemaName}</option>
                            ))}
                        </select>
                        <select
                            className="form-control mb-2"
                            value={selectedHallId}
                            onChange={(e) => setSelectedHallId(e.target.value)}
                            disabled={halls.length === 0}
                        >
                            <option value="">{halls.length === 0 ? 'Chưa có phòng chiếu' : 'Chọn phòng chiếu'}</option>
                            {halls.map((hall) => (
                                <option key={hall.hallId} value={hall.hallId}>{hall.hallName}</option>
                            ))}
                        </select>
                    </div>
                    <div className="mb-2">
                        <button className="btn btn-primary mr-2" type="button" onClick={startCreateHall} disabled={!selectedCinemaId}>
                            <i className="fas fa-plus"></i> Thêm phòng chiếu
                        </button>
                        <button className="btn btn-danger" type="button" onClick={() => selectedHall && deleteHall(selectedHall)} disabled={!selectedHall}>
                            <i className="fas fa-trash"></i> Xóa phòng chiếu
                        </button>
                    </div>
                </div>

                <form onSubmit={submitHall}>
                    <div className="row">
                        <div className="col-lg-4">
                            <div className="form-group">
                                <label>Tên phòng chiếu</label>
                                <input
                                    className="form-control"
                                    value={hallForm.hallName}
                                    onChange={(e) => setHallForm({ ...hallForm, hallName: e.target.value })}
                                    required
                                />
                            </div>
                            <div className="form-group">
                                <label>Loại phòng</label>
                                <select className="form-control" value={hallForm.hallTypeId} onChange={(e) => setHallForm({ ...hallForm, hallTypeId: e.target.value })} required>
                                    <option value="">Chọn loại phòng</option>
                                    {lookups.hallTypes.map((type) => (
                                        <option key={type.hallTypeId} value={type.hallTypeId}>{getLookupLabel(type, 'hall')}</option>
                                    ))}
                                </select>
                            </div>
                            <div className="form-group">
                                <label>Số lượng hàng ghế</label>
                                <input
                                    type="number"
                                    min="1"
                                    max="25"
                                    className="form-control"
                                    value={hallForm.totalRows}
                                    onChange={(e) => updateHallSize('totalRows', e.target.value)}
                                    required
                                />
                            </div>
                            <div className="form-group">
                                <label>Số lượng cột ghế</label>
                                <input
                                    type="number"
                                    min="1"
                                    max="15"
                                    className="form-control"
                                    value={hallForm.totalCols}
                                    onChange={(e) => updateHallSize('totalCols', e.target.value)}
                                    required
                                />
                            </div>
                            <div className="form-group">
                                <label>Trạng thái phòng chiếu</label>
                                <select
                                    className="form-control"
                                    value={hallForm.status}
                                    onChange={(e) => setHallForm({ ...hallForm, status: e.target.value })}
                                    disabled={!editingHallId}
                                >
                                    {hallStatusOptions.map((status) => (
                                        <option key={status.value} value={status.value}>{status.label}</option>
                                    ))}
                                </select>
                            </div>
                            <div className="form-group">
                                <label>Loại ghế để gán</label>
                                <select
                                    className="form-control"
                                    value={selectedSeatTypeId}
                                    onChange={(e) => setSelectedSeatTypeId(e.target.value)}
                                    disabled={lookups.seatTypes.length === 0}
                                >
                                    {lookups.seatTypes.map((type) => (
                                        <option key={type.seatTypeId} value={type.seatTypeId}>{getLookupLabel(type, 'seat')}</option>
                                    ))}
                                </select>
                            </div>
                            <div className="small text-muted">
                                Tổng số ghế: <strong>{hallSeats.length || hallForm.totalSeats}</strong>
                                {editingHallId && <span className="ml-2">Trạng thái: <strong>{getHallStatusLabel(hallForm.status)}</strong></span>}
                            </div>
                        </div>

                        <div className="col-lg-8">
                            <div className="text-center bg-light border rounded py-2 mb-3 font-weight-bold">MÀN HÌNH</div>
                            {loadingSeats ? (
                                <div className="text-center py-5"><div className="spinner-border text-primary"></div></div>
                            ) : (
                                <div className="pb-3" style={{ overflowX: 'auto' }}>
                                    <div className="mx-auto" style={{ minWidth: `${Math.max(Number(hallForm.totalCols) || 1, 6) * 46 + 80}px`, maxWidth: '760px' }}>
                                        {groupedHallSeats.map((row) => (
                                            <div className="d-flex align-items-center justify-content-center mb-2" key={row.label}>
                                                <span className="text-center text-muted" style={{ width: '28px' }}>{row.label}</span>
                                                <div className="d-flex justify-content-center" style={{ gap: '6px' }}>
                                                    {row.seats
                                                        .slice()
                                                        .sort((a, b) => Number(a.colNumber) - Number(b.colNumber))
                                                        .map((seat) => (
                                                            <button
                                                                key={seat.seatCode}
                                                                type="button"
                                                                className="btn btn-sm"
                                                                style={{
                                                                    ...getSeatStyle(lookups.seatTypes, seat.seatTypeId),
                                                                    width: '36px',
                                                                    height: '30px',
                                                                    padding: 0,
                                                                    borderWidth: '1px',
                                                                    fontWeight: 700,
                                                                }}
                                                                title={`${seat.seatCode} - ${getSeatTypeName(lookups.seatTypes, seat.seatTypeId)}`}
                                                                onClick={() => changeSeatType(seat.seatCode)}
                                                            >
                                                                {seat.colNumber}
                                                            </button>
                                                        ))}
                                                </div>
                                                <span className="text-center text-muted" style={{ width: '28px' }}>{row.label}</span>
                                            </div>
                                        ))}
                                    </div>
                                </div>
                            )}

                            <div className="d-flex flex-wrap justify-content-center mb-3">
                                {lookups.seatTypes.map((type) => (
                                    <span className="d-inline-flex align-items-center mr-3 mb-2" key={type.seatTypeId}>
                                        <span
                                            className="border rounded mr-1"
                                            style={{ width: '18px', height: '18px', ...getSeatStyle(lookups.seatTypes, type.seatTypeId) }}
                                        ></span>
                                        {getLookupLabel(type, 'seat')}
                                    </span>
                                ))}
                            </div>

                            <div className="text-center">
                                <button className="btn btn-primary mr-2" type="submit" disabled={saving || !selectedCinemaId}>
                                    {saving ? 'Đang lưu...' : 'Lưu'}
                                </button>
                                <button className="btn btn-secondary" type="button" onClick={cancelHallChanges}>Hủy bỏ</button>
                            </div>
                        </div>
                    </div>
                </form>
            </div>
        </div>
    );

    const renderPrices = () => (
        <>
            <div className="card">
                <div className="card-body">
                    <div className="d-flex flex-wrap align-items-end justify-content-between">
                        <form className="form-inline mb-2" onSubmit={(e) => { e.preventDefault(); loadTicketPrices(); }}>
                            <div className="mr-2 mb-2">
                                <label className="d-block mb-1">Rạp</label>
                                {renderCinemaFilter()}
                            </div>
                            <button className="btn btn-primary mb-2" type="submit"><i className="fas fa-filter"></i> Lọc</button>
                        </form>
                        <button className="btn btn-primary mb-2" type="button" onClick={openCreatePriceModal}>
                            <i className="fas fa-plus"></i> Thêm giá vé
                        </button>
                    </div>
                </div>
            </div>

            <div className="card">
                <div className="card-header">
                    <h3 className="card-title mb-0"><i className="fas fa-table mr-2"></i>Danh sách giá vé</h3>
                </div>
                <div className="card-body">
                    {loading ? (
                        <div className="text-center py-5"><div className="spinner-border text-primary"></div></div>
                    ) : (
                        <div className="table-responsive">
                            <table className="table table-bordered table-striped">
                                <thead>
                                    <tr>
                                        <th>Rạp</th>
                                        <th>Loại phòng</th>
                                        <th>Loại ghế</th>
                                        <th>Loại ngày</th>
                                        <th>Khung giờ</th>
                                        <th>Giá</th>
                                        <th style={{ width: '105px' }}>Thao tác</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {ticketPrices.length === 0 ? (
                                        <tr><td colSpan="7" className="text-center">Chưa có cấu hình giá vé</td></tr>
                                    ) : ticketPrices.map((item) => {
                                        const price = getPrice(item);
                                        return (
                                            <tr key={price.priceId}>
                                                <td>{item.cinema?.cinemaName || '-'}</td>
                                                <td>{getLookupLabel(item.hallType, 'hall')}</td>
                                                <td>{getLookupLabel(item.seatType, 'seat')}</td>
                                                <td>{getLookupLabel(item.dayType, 'day')}</td>
                                                <td>{getTimeSlotLabel(price.timeSlot)}</td>
                                                <td>{formatCurrency(price.basePrice)}</td>
                                                <td className="text-center">
                                                    <button className="btn btn-sm btn-info mr-1" type="button" onClick={() => editTicketPrice(item)}>
                                                        <i className="fas fa-edit"></i>
                                                    </button>
                                                    <button className="btn btn-sm btn-danger" type="button" onClick={() => deleteTicketPrice(item)}>
                                                        <i className="fas fa-trash"></i>
                                                    </button>
                                                </td>
                                            </tr>
                                        );
                                    })}
                                </tbody>
                            </table>
                        </div>
                    )}
                </div>
            </div>

            {showPriceModal && (
                <div className="modal d-block" tabIndex="-1" role="dialog">
                    <div className="modal-dialog modal-lg" role="document">
                        <div className="modal-content">
                            <form onSubmit={submitTicketPrice}>
                                <div className="modal-header">
                                    <h5 className="modal-title">{editingPriceId ? 'Cập nhật giá vé' : 'Thêm giá vé'}</h5>
                                    <button type="button" className="close" onClick={closePriceModal}>&times;</button>
                                </div>
                                <div className="modal-body">
                                    <div className="row">
                                        <div className="col-md-6 form-group">
                                            <label>Rạp</label>
                                            <select className="form-control" value={priceForm.cinemaId} onChange={(e) => setPriceForm({ ...priceForm, cinemaId: e.target.value })} required>
                                                <option value="">Chọn rạp</option>
                                                {cinemas.map((cinema) => <option key={cinema.cinemaId} value={cinema.cinemaId}>{cinema.cinemaName}</option>)}
                                            </select>
                                            <small className="text-muted">{selectedPriceCinema?.address || ''}</small>
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Loại phòng</label>
                                            <select className="form-control" value={priceForm.hallTypeId} onChange={(e) => setPriceForm({ ...priceForm, hallTypeId: e.target.value })} required>
                                                <option value="">Chọn loại phòng</option>
                                                {lookups.hallTypes.map((type) => <option key={type.hallTypeId} value={type.hallTypeId}>{getLookupLabel(type, 'hall')}</option>)}
                                            </select>
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Loại ghế</label>
                                            <select className="form-control" value={priceForm.seatTypeId} onChange={(e) => setPriceForm({ ...priceForm, seatTypeId: e.target.value })} required>
                                                <option value="">Chọn loại ghế</option>
                                                {lookups.seatTypes.map((type) => <option key={type.seatTypeId} value={type.seatTypeId}>{getLookupLabel(type, 'seat')}</option>)}
                                            </select>
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Loại ngày</label>
                                            <select className="form-control" value={priceForm.dayTypeId} onChange={(e) => setPriceForm({ ...priceForm, dayTypeId: e.target.value })} required>
                                                <option value="">Chọn loại ngày</option>
                                                {lookups.dayTypes.map((type) => <option key={type.dayTypeId} value={type.dayTypeId}>{getLookupLabel(type, 'day')}</option>)}
                                            </select>
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Khung giờ</label>
                                            <select className="form-control" value={priceForm.timeSlot} onChange={(e) => setPriceForm({ ...priceForm, timeSlot: e.target.value })}>
                                                {timeSlotOptions.map((option) => (
                                                    <option key={option.value} value={option.value}>{option.label}</option>
                                                ))}
                                            </select>
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Giá cơ bản</label>
                                            <input type="number" min="0" className="form-control" value={priceForm.basePrice} onChange={(e) => setPriceForm({ ...priceForm, basePrice: e.target.value })} required />
                                        </div>
                                    </div>
                                </div>
                                <div className="modal-footer">
                                    <button type="button" className="btn btn-secondary" onClick={closePriceModal}>Đóng</button>
                                    <button className="btn btn-primary" type="submit" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu'}</button>
                                </div>
                            </form>
                        </div>
                    </div>
                </div>
            )}
            {showPriceModal && <div className="modal-backdrop fade show"></div>}
        </>
    );

    const titleMap = {
        showtimes: 'Quản lý lịch chiếu',
        halls: 'Quản lý phòng chiếu',
        'ticket-prices': 'Quản lý giá vé',
    };

    return (
        <div className="content-wrapper">
            <div className="content-header">
                <div className="container-fluid">
                    <h1 className="m-0">{titleMap[section] || 'Quản lý rạp'}</h1>
                </div>
            </div>
            <section className="content">
                <div className="container-fluid">
                    {error && <div className="alert alert-warning">{error}</div>}
                    {section === 'halls' ? renderHalls() : section === 'ticket-prices' ? renderPrices() : renderShowtimes()}
                </div>
            </section>
        </div>
    );
};

export default CinemaManager;
