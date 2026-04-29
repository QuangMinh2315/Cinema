import { useState } from 'react';
import { bookingApi } from '../../../services/api';
import { useBooking } from '../../../context/BookingContext';
import './Invoice.css';

export default function Invoice() {
  const {
    cinema, movie, hall, showtime, selectedSeats, selectedProducts,
    subtotalTickets, subtotalProducts, discountAmount, totalAmount,
    voucherCode, voucher, order, setOrder, reset,
  } = useBooking();
  const [payMethod, setPayMethod] = useState('momo');
  const [processing, setProcessing] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState(false);

  const formatPrice = (p) => new Intl.NumberFormat('vi-VN').format(p) + 'đ';

  const handleSubmit = async () => {
    setProcessing(true);
    setError('');
    try {
      // Create booking
      const bookingData = {
        userId: 1, // Demo user
        showtimeId: showtime.id,
        showtimeSeatIds: selectedSeats.map(s => s.id),
        products: selectedProducts.map(p => ({
          productId: p.product.id,
          quantity: p.quantity,
        })),
        discountAmount: discountAmount,
        pointsRedeemed: 0,
        pointsDiscount: 0,
        voucherId: voucher?.id || null,
        promotionId: null,
      };

      const createdOrder = await bookingApi.create(bookingData);
      setOrder(createdOrder);

      // Simulate payment
      await bookingApi.addPayment(createdOrder.id, {
        method: payMethod,
        amount: createdOrder.totalAmount,
        status: 'success',
        paidAt: new Date().toISOString(),
      });

      setSuccess(true);
    } catch (err) {
      setError(err.message || 'Đã có lỗi xảy ra. Vui lòng thử lại.');
    } finally {
      setProcessing(false);
    }
  };

  if (success) {
    return (
      <div className="invoice-success" id="booking-success">
        <div className="invoice-success__card">
          <div className="invoice-success__icon">✅</div>
          <h2 className="invoice-success__title">Đặt vé thành công!</h2>
          <p className="invoice-success__subtitle">Cảm ơn bạn đã đặt vé tại CineVerse</p>

          <div className="invoice-success__ticket">
            <div className="invoice-success__ticket-header">
              <span>🎬 CINEVERSE</span>
              <span className="invoice-success__order-code">{order?.orderCode}</span>
            </div>

            <div className="invoice-success__ticket-body">
              <div className="invoice-success__ticket-row">
                <span className="invoice-success__ticket-label">Phim</span>
                <strong>{movie?.title}</strong>
              </div>
              <div className="invoice-success__ticket-row">
                <span className="invoice-success__ticket-label">Rạp</span>
                <span>{cinema?.name} • {hall?.name}</span>
              </div>
              <div className="invoice-success__ticket-row">
                <span className="invoice-success__ticket-label">Suất chiếu</span>
                <span>{showtime?.showDate?.split('T')[0]} • {showtime?.startTime?.split(':').slice(0, 2).join(':')}</span>
              </div>
              <div className="invoice-success__ticket-row">
                <span className="invoice-success__ticket-label">Ghế</span>
                <span className="invoice-success__seat-list">
                  {selectedSeats.map(s => s.seatCode).join(', ')}
                </span>
              </div>
              <div className="invoice-success__ticket-row invoice-success__ticket-total">
                <span>Tổng thanh toán</span>
                <strong>{formatPrice(order?.totalAmount || totalAmount)}</strong>
              </div>
            </div>

            <div className="invoice-success__ticket-qr">
              <div className="invoice-success__qr-placeholder">
                <span>📱</span>
                <small>QR Code</small>
              </div>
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
                  <p>{movie?.durationMin} phút • {movie?.rated || 'P'}</p>
                  <p>{cinema?.name}</p>
                  <p>{hall?.name}</p>
                  <p>{showtime?.showDate?.split('T')[0]} • {showtime?.startTime?.split(':').slice(0, 2).join(':')}</p>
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
                      <tr key={p.product.id}>
                        <td>{p.product.name}</td>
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
