import { useState } from 'react';
import { bookingApi, promotionApi } from '../../../services/api';
import { useBooking } from '../../../context/BookingContext';
import { useAuth } from '../../../context/AuthContext';
import './Invoice.css';
import { generateQrCodeUrl, BANK_ID, ACCOUNT_NO, ACCOUNT_NAME } from '../../../staticThing';

export default function Invoice() {
  const {
    cinema, movie, hall, showtime, selectedSeats, selectedProducts,
    subtotalTickets, subtotalProducts, discountAmount, totalAmount,
    voucherCode, voucher, order, setOrder, reset,
  } = useBooking();
  const { user } = useAuth();
  const [payMethod, setPayMethod] = useState('momo');
  const [processing, setProcessing] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState(false);

  const formatPrice = (p) => new Intl.NumberFormat('vi-VN').format(p) + 'đ';
  const orderTickets = order?.tickets || [];
  const getOrderValue = (camelName, pascalName) => (
    order?.[camelName] ?? order?.[pascalName] ?? order?.booking?.[camelName] ?? order?.booking?.[pascalName]
  );

  const handleSubmit = async () => {
    setProcessing(true);
    setError('');
    try {
      // Use authenticated user ID, fallback to 1 for demo/guest mode
      const userId = user?.userId ?? user?.UserId ?? 1;
      const stId = showtime?.showtimeId ?? showtime?.ShowtimeId;
      const cinemaId = cinema?.cinemaId ?? cinema?.CinemaId;
      const hallId = hall?.hallId ?? hall?.HallId;

      if (!stId) {
        setError('Thiếu thông tin suất chiếu. Vui lòng quay lại chọn suất chiếu.');
        setProcessing(false);
        return;
      }

      if (!selectedSeats || selectedSeats.length === 0) {
        setError('Vui lòng chọn ít nhất một ghế.');
        setProcessing(false);
        return;
      }
      if (!cinemaId || !hallId) {
        setError('Thiếu thông tin rạp hoặc phòng chiếu. Vui lòng quay lại chọn rạp hoặc phòng chiếu.');
        setProcessing(false);
        return;
      }
      let serverDiscountAmount = 0;
      const appliedPromoCode = voucherCode?.trim();
      if (appliedPromoCode) {
        const validation = await promotionApi.validate({
          promoCode: appliedPromoCode,
          userId,
          orderAmount: subtotalTickets + subtotalProducts,
        });
        serverDiscountAmount = Number(validation.discountAmount || 0);
      }

      // Build booking payload matching CreateBookingDto exactly
      const bookingData = {
        userId: userId,
        cinemaId: cinemaId,
        hallId: hallId,
        showtimeId: stId,
        seats: selectedSeats.map(s => ({
          seatId: s.seatId,
          price: s.finalPrice || 85000,
        })),
        concessions: selectedProducts
          .filter(p => p.product && p.quantity > 0)
          .map(p => ({
            itemId: p.product.itemId,
            quantity: p.quantity,
          })),
        discountAmount: serverDiscountAmount,
        promoCode: appliedPromoCode || undefined,
        bookingChannel: 'web',
      };

      console.log('[Booking] Submitting payload:', JSON.stringify(bookingData, null, 2));

      const createdOrder = await bookingApi.create(bookingData);
      console.log('[Booking] Created order:', createdOrder);
      setOrder(createdOrder);

      // Add payment record (simulate payment success)
      const payMethodId =
        payMethod === 'momo' ? 1
          : payMethod === 'zalopay' ? 2
            : payMethod === 'vnpay' ? 3
              : payMethod === 'visa' ? 4
                : payMethod === 'atm' ? 5
                  : payMethod === 'qrbank' ? 6
                    : 1;

      const bookingId = createdOrder.bookingId ?? createdOrder.BookingId;
      const payAmount = createdOrder.finalAmount ?? createdOrder.FinalAmount ?? createdOrder.totalAmount ?? createdOrder.TotalAmount ?? totalAmount;

      await bookingApi.addPayment(bookingId, {
        methodId: payMethodId,
        amount: payAmount,
        status: 'success',
        transactionRef: `TXN${Date.now()}`,
        paidAt: new Date().toISOString(),
      });

      console.log('[Booking] Payment added successfully');
      let paidOrder = { ...createdOrder, methodId: payMethodId };
      try {
        const orderDetail = await bookingApi.getById(bookingId);
        paidOrder = {
          ...paidOrder,
          ...(orderDetail?.booking || {}),
          tickets: orderDetail?.tickets || [],
          concessions: orderDetail?.concessions || [],
          payments: orderDetail?.payments || [],
          promotions: orderDetail?.promotions || [],
        };
      } catch (detailErr) {
        console.warn('[Booking] Created order but failed to reload detail:', detailErr);
      }
      setOrder(paidOrder);
      setSuccess(true);
    } catch (err) {
      console.error('[Booking] Error:', err);
      setError(err.message || 'Đã có lỗi xảy ra. Vui lòng thử lại.');
    } finally {
      setProcessing(false);
    }
  };

  if (success) {
    const qrAmount = getOrderValue('finalAmount', 'FinalAmount') ?? getOrderValue('totalAmount', 'TotalAmount') ?? totalAmount;
    const bookingCode = getOrderValue('bookingCode', 'BookingCode') ?? 'BOOKING';
    const startTime = showtime?.startTime || getOrderValue('startTime', 'StartTime');
    const methodId = order?.methodId ?? order?.MethodId;
    const qrUrl = generateQrCodeUrl(qrAmount, bookingCode);
    return (
      <div className="invoice-success" id="booking-success">
        <div className="invoice-success__card">
          <div className="invoice-success__icon">✅</div>
          <h2 className="invoice-success__title">Đặt vé thành công!</h2>
          <p className="invoice-success__subtitle">Cảm ơn bạn đã đặt vé tại CineMiu</p>

          <div className="invoice-success__ticket">
            <div className="invoice-success__ticket-header">
              <span>🎬 CINEMIU</span>
              <span className="invoice-success__order-code">{bookingCode}</span>
            </div>

            <div className="invoice-success__ticket-body">
              <div className="invoice-success__ticket-row">
                <span className="invoice-success__ticket-label">Phim</span>
                <strong>{movie?.title}</strong>
              </div>
              <div className="invoice-success__ticket-row">
                <span className="invoice-success__ticket-label">Rạp</span>
                <span>{(cinema?.name || 'Chưa xác định')} • {(hall?.name || 'Chưa xác định')}</span>
              </div>
              <div className="invoice-success__ticket-row">
                <span className="invoice-success__ticket-label">Suất chiếu</span>
                <span>{startTime?.split('T')[0]} • {startTime?.split('T')[1]?.split(':').slice(0, 2).join(':')}</span>
              </div>
              <div className="invoice-success__ticket-row">
                <span className="invoice-success__ticket-label">Ghế</span>
                <span className="invoice-success__seat-list">
                  {selectedSeats.length > 0 ? selectedSeats.map(s => s.seatCode).join(', ') : (order?.seatCodes || order?.SeatCodes)}
                </span>
              </div>
              <div className="invoice-success__ticket-row invoice-success__ticket-total">
                <span>Tổng thanh toán</span>
                <strong>{formatPrice(qrAmount)}</strong>
              </div>
            </div>

            <div className="invoice-success__ticket-qr">
              {orderTickets.length > 0 ? (
                <div className="invoice-success__checkin-list">
                  <h3>Mã check-in</h3>
                  <p>Xuất trình mã này tại rạp để nhân viên quét và check-in vé.</p>
                  {orderTickets.map((ticket) => (
                    <div key={ticket.ticketId || ticket.TicketId || ticket.qrCode} className="invoice-success__checkin-item">
                      <span>{ticket.seatCode || ticket.SeatCode || ticket.seatId || ticket.SeatId}</span>
                      <code>{ticket.qrCode || ticket.QrCode}</code>
                    </div>
                  ))}
                </div>
              ) : (
                <div className="invoice-success__qr-placeholder">
                  {methodId === 6 ? (
                  <div className="invoice-success__qr-container">
                    <img src={qrUrl} alt="QR Code" className="invoice-success__qr-img" />
                    <div className="invoice-success__bank-info">
                      <p><strong>Ngân hàng:</strong> {BANK_ID}</p>
                      <p><strong>STK:</strong> {ACCOUNT_NO}</p>
                      <p><strong>Chủ tài khoản:</strong> {ACCOUNT_NAME}</p>
                      <p><strong>Số tiền:</strong> {formatPrice(qrAmount)}</p>
                      <p><strong>Nội dung:</strong> Đặt vé CineMiu </p>
                    </div>
                  </div>
                  ) : (
                    <span className="invoice-success__pay-method-name">{payMethod.toUpperCase()}</span>
                  )}
                </div>
              )}
            </div>
          </div>

          <button className="invoice-success__btn" onClick={reset} id="book-again-btn">
            Đặt vé mới
          </button>
        </div>
      </div>
    );
  }

  return (
    <div className="invoice" id="invoice-step">
      <h2 className="section-title">Xác nhận & Thanh toán</h2>

      <div className="invoice__layout">
        <div className="invoice__details">
          {/* Movie Info */}
          <div className="invoice-card">
            <div className="invoice-card__header">
              <span className="invoice-card__icon">🎬</span>
              <h3>Thông tin phim</h3>
            </div>
            <div className="invoice-card__body">
              <div className="invoice-card__movie">
                {movie?.posterUrl && <img src={movie.posterUrl} alt="" className="invoice-card__poster" />}
                <div>
                  <strong className="invoice-card__movie-title">{movie?.title}</strong>
                  <p>{movie?.durationMins} phút • {movie?.ageRating || 'P'}</p>
                  <p>{cinema?.cinemaName}</p>
                  <p>{hall?.hallName}</p>
                  <p>{showtime?.startTime?.split('T')[0]} • {showtime?.startTime?.split('T')[1]?.split(':').slice(0, 2).join(':')}</p>
                </div>
              </div>
            </div>
          </div>

          {/* Seats */}
          <div className="invoice-card">
            <div className="invoice-card__header">
              <span className="invoice-card__icon">💺</span>
              <h3>Ghế đã chọn ({selectedSeats.length})</h3>
            </div>
            <div className="invoice-card__body">
              <table className="invoice-table">
                <thead>
                  <tr>
                    <th>Ghế</th>
                    <th>Giá</th>
                  </tr>
                </thead>
                <tbody>
                  {selectedSeats.map(s => (
                    <tr key={s.id}>
                      <td><strong>{s.seatCode}</strong></td>
                      <td>{formatPrice(s.finalPrice)}</td>
                    </tr>
                  ))}
                  <tr className="invoice-table__subtotal">
                    <td>Tạm tính vé</td>
                    <td><strong>{formatPrice(subtotalTickets)}</strong></td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>

          {/* Food */}
          {selectedProducts.length > 0 && (
            <div className="invoice-card">
              <div className="invoice-card__header">
                <span className="invoice-card__icon">🍿</span>
                <h3>Đồ ăn & Thức uống</h3>
              </div>
              <div className="invoice-card__body">
                <table className="invoice-table">
                  <thead>
                    <tr>
                      <th>Sản phẩm</th>
                      <th>SL</th>
                      <th>Thành tiền</th>
                    </tr>
                  </thead>
                  <tbody>
                    {selectedProducts.map(p => (
                      <tr key={p.product.itemId}>
                        <td>{p.product.itemName}</td>
                        <td>{p.quantity}</td>
                        <td>{formatPrice(p.product.price * p.quantity)}</td>
                      </tr>
                    ))}
                    <tr className="invoice-table__subtotal">
                      <td colSpan="2">Tạm tính đồ ăn</td>
                      <td><strong>{formatPrice(subtotalProducts)}</strong></td>
                    </tr>
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {/* Payment Method */}
          <div className="invoice-card">
            <div className="invoice-card__header">
              <span className="invoice-card__icon">💳</span>
              <h3>Phương thức thanh toán</h3>
            </div>
            <div className="invoice-card__body">
              <div className="invoice-pay-methods">
                {[
                  { id: 'momo', label: 'Ví MoMo', icon: '📱', color: '#d82d8b' },
                  { id: 'zalopay', label: 'ZaloPay', icon: '💙', color: '#0068ff' },
                  { id: 'vnpay', label: 'VNPay', icon: '🏦', color: '#e21e2c' },
                  { id: 'visa', label: 'Visa / Mastercard', icon: '💳', color: '#1a1f71' },
                  { id: 'atm', label: 'Thẻ ATM nội địa', icon: '🏧', color: '#2ecc71' },
                  { id: 'qrbank', label: 'Bank QR', icon: '🪙', color: '#1a1f71' },
                ].map(method => (
                  <button
                    key={method.id}
                    className={`invoice-pay-method ${payMethod === method.id ? 'invoice-pay-method--active' : ''}`}
                    onClick={() => setPayMethod(method.id)}
                    id={`pay-${method.id}`}
                  >
                    <span className="invoice-pay-method__icon">{method.icon}</span>
                    <span className="invoice-pay-method__label">{method.label}</span>
                    <span className={`invoice-pay-method__radio ${payMethod === method.id ? 'invoice-pay-method__radio--checked' : ''}`} />
                  </button>
                ))}
              </div>
            </div>
          </div>
        </div>

        {/* Payment Summary */}
        <div className="invoice__sidebar">
          <div className="invoice-total-card">
            <h3 className="invoice-total-card__title">Hóa đơn thanh toán</h3>

            <div className="invoice-total-card__lines">
              <div className="invoice-total-card__line">
                <span>Vé xem phim ({selectedSeats.length})</span>
                <span>{formatPrice(subtotalTickets)}</span>
              </div>
              <div className="invoice-total-card__line">
                <span>Đồ ăn & Thức uống</span>
                <span>{formatPrice(subtotalProducts)}</span>
              </div>
              {discountAmount > 0 && (
                <div className="invoice-total-card__line invoice-total-card__line--discount">
                  <span>Giảm giá {voucherCode && `(${voucherCode})`}</span>
                  <span>-{formatPrice(discountAmount)}</span>
                </div>
              )}
            </div>

            <div className="invoice-total-card__total">
              <span>Tổng thanh toán</span>
              <strong>{formatPrice(totalAmount)}</strong>
            </div>

            {error && <p className="invoice-total-card__error">{error}</p>}

            <button
              className="invoice-total-card__btn"
              onClick={handleSubmit}
              disabled={processing}
              id="submit-payment-btn"
            >
              {processing ? (
                <span className="invoice-total-card__spinner">⏳ Đang xử lý...</span>
              ) : (
                `Thanh toán ${formatPrice(totalAmount)}`
              )}
            </button>

            <p className="invoice-total-card__note">
              Bằng việc thanh toán, bạn đồng ý với <a href="#">Điều khoản sử dụng</a> và <a href="#">Chính sách bảo mật</a> của CineVerse.
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}
