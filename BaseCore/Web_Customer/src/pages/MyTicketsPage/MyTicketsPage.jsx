import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { bookingApi } from '../../services/api';
import { useAuth } from '../../context/AuthContext';
import './MyTicketsPage.css';

const getBookingId = (booking) => booking?.bookingId ?? booking?.BookingId ?? booking?.id;
const getTicketId = (ticket) => ticket?.ticketId ?? ticket?.TicketId;

const statusLabels = {
  pending: 'Chờ thanh toán',
  confirmed: 'Đã thanh toán',
  paid: 'Đã thanh toán',
  completed: 'Hoàn tất',
  cancelled: 'Đã hủy',
};

const paymentLabels = {
  success: 'Đã thanh toán',
  pending: 'Chờ thanh toán',
  failed: 'Thanh toán lỗi',
  refunded: 'Đã hoàn tiền',
};

function formatCurrency(value) {
  return `${Number(value || 0).toLocaleString('vi-VN')}đ`;
}

function formatDateTime(value) {
  if (!value) return '-';
  return new Date(value).toLocaleString('vi-VN', {
    hour: '2-digit',
    minute: '2-digit',
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  });
}

function normalizeTicketBundle(item) {
  const booking = item?.booking || item || {};
  return {
    booking,
    tickets: item?.tickets || [],
    concessions: item?.concessions || [],
    payments: item?.payments || [],
    promotions: item?.promotions || [],
  };
}

export default function MyTicketsPage() {
  const { user, isLoggedIn } = useAuth();
  const userId = user?.userId ?? user?.UserId;
  const [ticketBundles, setTicketBundles] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [copiedTicketId, setCopiedTicketId] = useState(null);
  const [cancellingId, setCancellingId] = useState(null);

  const normalizedTickets = useMemo(
    () => ticketBundles.map(normalizeTicketBundle),
    [ticketBundles]
  );

  const loadTickets = useCallback(async () => {
    if (!userId) return;

    setLoading(true);
    setError('');
    try {
      const data = await bookingApi.getByUser(userId);
      setTicketBundles(Array.isArray(data) ? data : []);
    } catch (err) {
      setError(err.message || 'Không tải được vé của bạn');
    } finally {
      setLoading(false);
    }
  }, [userId]);

  useEffect(() => {
    if (!isLoggedIn || !userId) return;
    loadTickets();
  }, [isLoggedIn, userId, loadTickets]);

  const copyQrCode = async (ticket) => {
    const ticketId = getTicketId(ticket);
    try {
      await navigator.clipboard.writeText(ticket.qrCode || '');
      setCopiedTicketId(ticketId);
      window.setTimeout(() => setCopiedTicketId(null), 1600);
    } catch {
      setCopiedTicketId(null);
    }
  };

  const cancelBooking = async (booking) => {
    const bookingId = getBookingId(booking);
    if (!bookingId || !window.confirm(`Hủy đặt vé ${booking.bookingCode}?`)) return;

    setCancellingId(bookingId);
    setError('');
    try {
      await bookingApi.cancel(bookingId, 'Khách hàng hủy vé');
      await loadTickets();
    } catch (err) {
      setError(err.message || 'Không hủy được vé');
    } finally {
      setCancellingId(null);
    }
  };

  if (!isLoggedIn) {
    return (
      <div className="my-tickets-page">
        <div className="my-tickets-page__container container">
          <div className="my-tickets-empty">
            <h1>Vé của tôi</h1>
            <p>Bạn cần đăng nhập để xem vé đã đặt.</p>
            <Link to="/login" className="my-tickets-empty__btn">Đăng nhập</Link>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="my-tickets-page" id="my-tickets-page">
      <div className="my-tickets-page__container container">
        <div className="my-tickets-page__header">
          <div>
            <h1>Vé của tôi</h1>
            <p>Theo dõi vé, QR check-in và trạng thái thanh toán.</p>
          </div>
          <Link to="/bookings" className="my-tickets-page__book-btn">Đặt vé mới</Link>
        </div>

        {error && <div className="my-tickets-alert">{error}</div>}

        {loading ? (
          <div className="my-tickets-list">
            {[1, 2, 3].map((item) => (
              <div key={item} className="skeleton my-tickets-skeleton" />
            ))}
          </div>
        ) : normalizedTickets.length === 0 ? (
          <div className="my-tickets-empty">
            <h2>Chưa có vé nào</h2>
            <p>Khi đặt vé thành công, vé và mã QR sẽ xuất hiện tại đây.</p>
            <Link to="/bookings" className="my-tickets-empty__btn">Đặt vé ngay</Link>
          </div>
        ) : (
          <div className="my-tickets-list">
            {normalizedTickets.map(({ booking, tickets, concessions, payments, promotions }) => {
              const bookingId = getBookingId(booking);
              const status = booking.status || 'pending';
              const payment = payments[0];
              const canCancel = ['pending', 'confirmed', 'paid'].includes(status)
                && !tickets.some((ticket) => ticket.isUsed)
                && (!booking.startTime || new Date(booking.startTime) > new Date());
              const seatCodes = tickets.map((ticket) => ticket.seatCode || ticket.seatId).join(', ');

              return (
                <article key={bookingId} className="my-ticket-card">
                  <div className="my-ticket-card__main">
                    {booking.posterUrl ? (
                      <img className="my-ticket-card__poster" src={booking.posterUrl} alt={booking.movieTitle || ''} />
                    ) : (
                      <div className="my-ticket-card__poster my-ticket-card__poster--empty">CINE</div>
                    )}

                    <div className="my-ticket-card__content">
                      <div className="my-ticket-card__topline">
                        <span className="my-ticket-card__code">{booking.bookingCode}</span>
                        <span className={`my-ticket-card__status my-ticket-card__status--${status}`}>
                          {statusLabels[status] || status}
                        </span>
                      </div>

                      <h2>{booking.movieTitle || 'Phim đã đặt'}</h2>
                      <div className="my-ticket-card__meta">
                        <span>{booking.cinemaName || '-'}</span>
                        <span>{booking.hallName || '-'}</span>
                        <span>{formatDateTime(booking.startTime)}</span>
                      </div>

                      <div className="my-ticket-card__summary">
                        <div>
                          <span>Ghế</span>
                          <strong>{seatCodes || '-'}</strong>
                        </div>
                        <div>
                          <span>Thanh toán</span>
                          <strong>{formatCurrency(booking.finalAmount)}</strong>
                        </div>
                        <div>
                          <span>Trạng thái tiền</span>
                          <strong>{paymentLabels[payment?.status] || payment?.status || 'Chưa có'}</strong>
                        </div>
                      </div>

                      {promotions.length > 0 && (
                        <div className="my-ticket-card__promo">
                          Voucher: {promotions.map((promo) => promo.promoCode).filter(Boolean).join(', ')}
                        </div>
                      )}

                      {concessions.length > 0 && (
                        <div className="my-ticket-card__concessions">
                          {concessions.map((item) => (
                            <span key={item.id}>{item.itemName || `Món #${item.itemId}`} x{item.quantity}</span>
                          ))}
                        </div>
                      )}
                    </div>
                  </div>

                  <div className="my-ticket-card__tickets">
                    {tickets.map((ticket) => {
                      const ticketId = getTicketId(ticket);
                      return (
                        <div key={ticketId} className="my-ticket-qr">
                          <div>
                            <span className="my-ticket-qr__seat">{ticket.seatCode || ticket.seatId}</span>
                            <span className={`my-ticket-qr__state ${ticket.isUsed ? 'my-ticket-qr__state--used' : ''}`}>
                              {ticket.isUsed ? 'Đã check-in' : 'Chưa check-in'}
                            </span>
                          </div>
                          <code>{ticket.qrCode}</code>
                          <div className="my-ticket-qr__actions">
                            <button type="button" onClick={() => copyQrCode(ticket)}>
                              {copiedTicketId === ticketId ? 'Đã sao chép' : 'Sao chép QR'}
                            </button>
                          </div>
                        </div>
                      );
                    })}
                  </div>

                  <div className="my-ticket-card__actions">
                    <span>Đặt lúc {formatDateTime(booking.createdAt)}</span>
                    {canCancel && (
                      <button
                        type="button"
                        onClick={() => cancelBooking(booking)}
                        disabled={cancellingId === bookingId}
                      >
                        {cancellingId === bookingId ? 'Đang hủy...' : 'Hủy vé'}
                      </button>
                    )}
                  </div>
                </article>
              );
            })}
          </div>
        )}
      </div>
    </div>
  );
}
