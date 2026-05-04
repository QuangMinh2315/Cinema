import { useState, useEffect, useMemo } from 'react';
import { showtimeApi } from '../../../services/api';
import { useBooking } from '../../../context/BookingContext';
import './ShowtimeSelect.css';

export default function ShowtimeSelect() {
  const { cinema, movie, selectShowDate, selectShowtime, showDate } = useBooking();
  const [showtimes, setShowtimes] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!cinema || !movie) return;
    showtimeApi
      .getAll({ movieId: movie.movieId, cinemaId: cinema.cinemaId })
      .then(data => setShowtimes(data))
      .catch(console.error)
      .finally(() => setLoading(false));
  }, [cinema, movie]);

  const dateGroups = useMemo(() => {
    const groups = {};
    showtimes.forEach(item => {
<<<<<<< HEAD
      // Backend trả về StartTime (ví dụ: 2026-05-01T10:00:00)
      const dateStr = item.showtime.startTime?.split('T')[0];
      if (!dateStr) return;
=======
      if (!item.showtime?.startTime) return;
      // startTime may be full ISO string: "2026-05-01T09:00:00"
      const dateStr = item.showtime.startTime.split('T')[0];
>>>>>>> origin/Mai
      if (!groups[dateStr]) groups[dateStr] = [];
      groups[dateStr].push(item);
    });
    return groups;
  }, [showtimes]);

  const dates = Object.keys(dateGroups).sort();

  // Generate date tabs for the next 7 days
  const dateTabs = useMemo(() => {
    const tabs = [];
    const now = new Date();
    for (let i = 0; i < 7; i++) {
      const d = new Date(now);
      d.setDate(now.getDate() + i);
      const dateStr = d.toISOString().split('T')[0];
      const dayNames = ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'];
      tabs.push({
        dateStr,
        dayName: i === 0 ? 'Hôm nay' : dayNames[d.getDay()],
        dayNum: d.getDate(),
        monthNum: d.getMonth() + 1,
        hasShowtimes: !!dateGroups[dateStr],
      });
    }
    return tabs;
  }, [dateGroups]);

  useEffect(() => {
    if (!showDate && dates.length > 0) {
      selectShowDate(dates[0]);
    }
  }, [dates, showDate, selectShowDate]);

  const currentShowtimes = showDate ? (dateGroups[showDate] || []) : [];

  // Group by hall
  const hallGroups = useMemo(() => {
    const groups = {};
    currentShowtimes.forEach(item => {
      const hallId = item.hall.hallId;
<<<<<<< HEAD
      if (!groups[hallId]) {
        groups[hallId] = {
          hall: item.hall,
          cinema: item.cinema,
          showtimes: []
        };
      }
      // Đẩy toàn bộ object showtime vào mảng
=======
      if (!groups[hallId]) groups[hallId] = { hall: item.hall, cinema: item.cinema, showtimes: [] };
>>>>>>> origin/Mai
      groups[hallId].showtimes.push(item.showtime);
    });
    return Object.values(groups);
  }, [currentShowtimes]);

  const formatTime = (t) => {
    if (!t) return '';
    const parts = t.split(':');
    return `${parts[0]}:${parts[1]}`;
  };

  const formatPrice = (p) => {
    return new Intl.NumberFormat('vi-VN').format(p) + 'đ';
  };

  if (loading) {
    return (
      <div className="showtime-select" id="showtime-select-step">
        <h2 className="section-title">Chọn suất chiếu</h2>
        <div className="showtime-select__loading">
          {[1, 2, 3, 4, 5, 6, 7].map(i => (
            <div key={i} className="skeleton" style={{ width: 70, height: 70, borderRadius: 12 }} />
          ))}
        </div>
        <div className="skeleton" style={{ height: 120, marginTop: 24, borderRadius: 16 }} />
      </div>
    );
  }

  return (
    <div className="showtime-select" id="showtime-select-step">
      <div className="showtime-select__header">
        <h2 className="section-title">Chọn suất chiếu</h2>
        <div className="showtime-select__info">
          <div className="showtime-select__movie-badge">
            {movie?.posterUrl && <img src={movie.posterUrl} alt="" className="showtime-select__movie-thumb" />}
            <div>
              <strong>{movie?.title}</strong>
              <span>{movie?.durationMins} phút • {cinema?.cinemaName}</span>
            </div>
          </div>
        </div>
      </div>

      <div className="showtime-select__dates">
        {dateTabs.map(tab => (
          <button
            key={tab.dateStr}
            className={`showtime-date-tab ${showDate === tab.dateStr ? 'showtime-date-tab--active' : ''} ${!tab.hasShowtimes ? 'showtime-date-tab--disabled' : ''}`}
            onClick={() => tab.hasShowtimes && selectShowDate(tab.dateStr)}
            disabled={!tab.hasShowtimes}
            id={`date-${tab.dateStr}`}
          >
            <span className="showtime-date-tab__day">{tab.dayName}</span>
            <span className="showtime-date-tab__num">{tab.dayNum}</span>
            <span className="showtime-date-tab__month">Th{tab.monthNum}</span>
          </button>
        ))}
      </div>

      {hallGroups.length === 0 ? (
        <div className="showtime-select__empty">
          <span>📅</span>
          <p>Không có suất chiếu trong ngày này</p>
        </div>
      ) : (
        <div className="showtime-select__halls">
          {hallGroups.map(group => (
            <div key={group.hall.hallId} className="showtime-hall">
              <div className="showtime-hall__header">
                <h3 className="showtime-hall__name">{group.hall.hallName}</h3>
                <span className="showtime-hall__format">
                  {group.hall.hallTypeId === 1 ? '2D' : group.hall.hallTypeId === 2 ? '3D' : group.hall.hallTypeId === 3 ? 'IMAX' : group.hall.hallTypeId === 4 ? '4DX' : '2D'}
                </span>
              </div>
              <div className="showtime-hall__times">
                {group.showtimes
                  .sort((a, b) => a.startTime.localeCompare(b.startTime))
                  .map(st => (
                    <button
<<<<<<< HEAD
                      key={st.showtimeId} // Backend dùng showtimeId làm khóa chính
                      className={`showtime-time-btn ${st.status !== 'active' ? 'showtime-time-btn--disabled' : ''}`}
                      onClick={() => st.status === 'active' && selectShowtime(st, group.hall)}
                      disabled={st.status !== 'active'}
                    >
                      {/* Chú ý: st ở đây chính là item.showtime từ Backend */}
                      <span className="showtime-time-btn__time">
                        {formatTime(st.startTime.split('T')[1])}
                      </span>
                      <span className="showtime-time-btn__price">
                        {/* Kiểm tra đúng tên thuộc tính trả về từ API (thường là basePrice) */}
                        {formatPrice(st.basePrice || 0)}
                      </span>
=======
                      key={st.showtimeId}
                      className={`showtime-time-btn ${st.status !== 'scheduled' ? 'showtime-time-btn--disabled' : ''}`}
                      onClick={() => st.status === 'scheduled' && selectShowtime(st, group.hall)}
                      disabled={st.status !== 'scheduled'}
                      id={`showtime-${st.showtimeId}`}
                    >
                      <span className="showtime-time-btn__time">{formatTime(st.startTime?.split('T')[1])}</span>
                      <span className="showtime-time-btn__price">85.000đ</span>
                      {st.isSpecial && <span className="showtime-time-btn__premiere">Đặc biệt</span>}
>>>>>>> origin/Mai
                    </button>
                  ))}
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
