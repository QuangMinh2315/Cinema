import { useState, useEffect, useMemo } from 'react';
import { showtimeApi, cinemaApi, lookupApi } from '../../../services/api';
import { useBooking } from '../../../context/BookingContext';
import './SeatSelect.css';

export default function SeatSelect() {
  const { showtime, hall, movie, cinema, selectedSeats, toggleSeat, confirmSeats, subtotalTickets } = useBooking();
  const [showtimeSeats, setShowtimeSeats] = useState([]);
  const [hallSeats, setHallSeats] = useState([]);
  const [seatTypes, setSeatTypes] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!showtime || !hall) return;
    Promise.all([
      showtimeApi.getById(showtime.id),
      cinemaApi.getSeats(hall.id),
      lookupApi.getAll(),
    ])
      .then(([stData, seats, lookups]) => {
        setShowtimeSeats(stData.seats || []);
        setHallSeats(seats || []);
        setSeatTypes(lookups.seatTypes || []);
      })
      .catch(console.error)
      .finally(() => setLoading(false));
  }, [showtime, hall]);

  // Merge seat info with showtime seat status
  const seatMap = useMemo(() => {
    const map = {};
    hallSeats.forEach(s => {
      map[s.id] = { ...s, status: 'available', showtimeSeatId: null, finalPrice: showtime?.basePrice || 0 };
    });
    showtimeSeats.forEach(ss => {
      if (map[ss.seatId]) {
        map[ss.seatId] = {
          ...map[ss.seatId],
          status: ss.status,
          showtimeSeatId: ss.id,
          finalPrice: ss.finalPrice || map[ss.seatId].finalPrice,
        };
      }
    });
    return map;
  }, [hallSeats, showtimeSeats, showtime]);

  // Group by rows
  const rows = useMemo(() => {
    const grouped = {};
    Object.values(seatMap).forEach(seat => {
      if (!grouped[seat.rowLabel]) grouped[seat.rowLabel] = [];
      grouped[seat.rowLabel].push(seat);
    });
    Object.values(grouped).forEach(row => row.sort((a, b) => a.colNumber - b.colNumber));
    return Object.entries(grouped).sort(([a], [b]) => a.localeCompare(b));
  }, [seatMap]);

  const seatTypeMap = useMemo(() => {
    const map = {};
    seatTypes.forEach(st => { map[st.id] = st; });
    return map;
  }, [seatTypes]);

  const handleSeatClick = (seat) => {
    if (seat.status !== 'available') return;
    toggleSeat({
      id: seat.showtimeSeatId || seat.id,
      seatId: seat.id,
      seatCode: seat.seatCode,
      seatTypeId: seat.seatTypeId,
      finalPrice: seat.finalPrice,
      rowLabel: seat.rowLabel,
      colNumber: seat.colNumber,
    });
  };

  const isSelected = (seat) => {
    const seatIdentifier = seat.showtimeSeatId || seat.id;
    return selectedSeats.some(s => s.id === seatIdentifier);
  };

  const getSeatClass = (seat) => {
    if (isSelected(seat)) return 'seat--selected';
    if (seat.status === 'booked' || seat.status === 'locked') return 'seat--booked';
    const type = seatTypeMap[seat.seatTypeId];
    if (type?.name?.toLowerCase().includes('vip')) return 'seat--vip';
    if (type?.name?.toLowerCase().includes('couple') || type?.name?.toLowerCase().includes('đôi')) return 'seat--couple';
    return 'seat--available';
  };

  const formatPrice = (p) => new Intl.NumberFormat('vi-VN').format(p) + 'đ';

  if (loading) {
    return (
      <div className="seat-select" id="seat-select-step">
        <h2 className="section-title">Chọn ghế</h2>
        <div className="skeleton" style={{ height: 400, borderRadius: 16 }} />
      </div>
    );
  }

  return (
    <div className="seat-select" id="seat-select-step">
      <h2 className="section-title">Chọn ghế ngồi</h2>

      <div className="seat-select__layout">
        <div className="seat-select__map-area">
          {/* Screen */}
          <div className="seat-select__screen-wrapper">
            <div className="seat-select__screen">
              <span>MÀN HÌNH</span>
            </div>
            <div className="seat-select__screen-glow" />
          </div>

          {/* Seats */}
          <div className="seat-select__grid">
            {rows.map(([rowLabel, seats]) => (
              <div key={rowLabel} className="seat-row">
                <span className="seat-row__label">{rowLabel}</span>
                <div className="seat-row__seats">
                  {seats.map(seat => (
                    <button
                      key={seat.id}
                      className={`seat ${getSeatClass(seat)}`}
                      onClick={() => handleSeatClick(seat)}
                      disabled={seat.status !== 'available' && !isSelected(seat)}
                      title={`${seat.seatCode} - ${formatPrice(seat.finalPrice)}`}
                      id={`seat-${seat.seatCode}`}
                    >
                      <span className="seat__code">{seat.colNumber}</span>
                    </button>
                  ))}
                </div>
                <span className="seat-row__label">{rowLabel}</span>
              </div>
            ))}
          </div>

          {/* Legend */}
          <div className="seat-select__legend">
            <div className="seat-legend-item">
              <div className="seat-legend-box seat-legend-box--available" />
              <span>Trống</span>
            </div>
            <div className="seat-legend-item">
              <div className="seat-legend-box seat-legend-box--selected" />
              <span>Đang chọn</span>
            </div>
            <div className="seat-legend-item">
              <div className="seat-legend-box seat-legend-box--booked" />
              <span>Đã đặt</span>
            </div>
            <div className="seat-legend-item">
              <div className="seat-legend-box seat-legend-box--vip" />
              <span>VIP</span>
            </div>
            <div className="seat-legend-item">
              <div className="seat-legend-box seat-legend-box--couple" />
              <span>Đôi</span>
            </div>
          </div>
        </div>

        {/* Summary */}
        <div className="seat-select__summary">
          <div className="seat-summary">
            <h3 className="seat-summary__title">Thông tin đặt vé</h3>

            <div className="seat-summary__movie">
              {movie?.posterUrl && <img src={movie.posterUrl} alt="" className="seat-summary__poster" />}
              <div>
                <strong>{movie?.title}</strong>
                <p>{cinema?.name} • {hall?.name}</p>
                <p>{showtime?.showDate?.split('T')[0]} • {showtime?.startTime?.split(':').slice(0, 2).join(':')}</p>
              </div>
            </div>

            <div className="seat-summary__seats">
              <h4>Ghế đã chọn ({selectedSeats.length})</h4>
              {selectedSeats.length === 0 ? (
                <p className="seat-summary__empty">Chưa chọn ghế nào</p>
              ) : (
                <div className="seat-summary__tags">
                  {selectedSeats.map(s => (
                    <span key={s.id} className="seat-summary__tag">
                      {s.seatCode}
                      <small>{formatPrice(s.finalPrice)}</small>
                    </span>
                  ))}
                </div>
              )}
            </div>

            <div className="seat-summary__total">
              <span>Tạm tính</span>
              <strong>{formatPrice(subtotalTickets)}</strong>
            </div>

            <button
              className="seat-summary__btn"
              onClick={confirmSeats}
              disabled={selectedSeats.length === 0}
              id="confirm-seats-btn"
            >
              Tiếp tục chọn đồ ăn →
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
