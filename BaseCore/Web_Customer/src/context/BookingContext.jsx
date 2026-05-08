import { createContext, useContext, useReducer, useCallback } from 'react';
import { useEffect } from 'react';
const BookingContext = createContext(null);

const initialState = {
  step: 1, // 1-6 depending on flow
  bookingFlow: 'cinema_first', // 'cinema_first' | 'movie_first'
  cinema: null,
  movie: null,
  showDate: null,
  showtime: null,
  hall: null,
  selectedSeats: [],
  selectedProducts: [], // { product, quantity }
  voucherCode: '',
  voucher: null,
  subtotalTickets: 0,
  subtotalProducts: 0,
  discountAmount: 0,
  totalAmount: 0,
  order: null,
  timeLeft: 600, // 10 minutes in seconds
  isTimerActive: false,
};

function bookingReducer(state, action) {
  switch (action.type) {
    case 'SET_STEP':
      return { ...state, step: action.payload };
    case 'SET_BOOKING_FLOW':
      return { ...initialState, bookingFlow: action.payload };
    case 'SELECT_CINEMA':
      return {
        ...state,
        cinema: action.payload,
        step: 2,
        movie: null,
        showDate: null,
        showtime: null,
        hall: null,
        selectedSeats: [],
        selectedProducts: [],
        voucher: null,
        voucherCode: '',
      };
    case 'SELECT_MOVIE':
      return {
        ...state,
        movie: action.payload,
        step: 3,
        showDate: null,
        showtime: null,
        hall: null,
        selectedSeats: [],
      };
    // Movie-first flow: select movie first (step 1 → step 2)
    case 'SELECT_MOVIE_FIRST':
      return {
        ...state,
        movie: action.payload,
        step: 2,
        cinema: null,
        showDate: null,
        showtime: null,
        hall: null,
        selectedSeats: [],
        selectedProducts: [],
        voucher: null,
        voucherCode: '',
      };
    // Movie-first flow: select cinema after movie (step 2 → step 3)
    case 'SELECT_CINEMA_FOR_MOVIE':
      return {
        ...state,
        cinema: action.payload,
        step: 3,
        showDate: null,
        showtime: null,
        hall: null,
        selectedSeats: [],
      };
    case 'SELECT_SHOWDATE':
      return { ...state, showDate: action.payload, showtime: null, hall: null, selectedSeats: [] };
    case 'SELECT_SHOWTIME':
      return {
        ...state,
        showtime: action.payload.showtime,
        hall: action.payload.hall,
        step: 4,
        selectedSeats: [],
      };
    case 'TOGGLE_SEAT': {
      const seat = action.payload;
      const exists = state.selectedSeats.find(s => s.id === seat.id);
      const selectedSeats = exists
        ? state.selectedSeats.filter(s => s.id !== seat.id)
        : [...state.selectedSeats, seat];
      const subtotalTickets = selectedSeats.reduce((sum, s) => sum + (s.finalPrice || 0), 0);
      return {
        ...state,
        selectedSeats,
        subtotalTickets,
        isTimerActive: selectedSeats.length > 0 // Start timer when first seat is selected
      };
    }
    case 'TICK_TIMER':
      return { ...state, timeLeft: Math.max(0, state.timeLeft - 1) };
    case 'CONFIRM_SEATS':
      return { ...state, step: 5 };
    case 'SET_PRODUCT_QTY': {
      const { product, quantity } = action.payload;
      let selectedProducts;
      if (quantity <= 0) {
        selectedProducts = state.selectedProducts.filter(p => p.product.itemId !== product.itemId);
      } else {
        const exists = state.selectedProducts.find(p => p.product.itemId === product.itemId);
        if (exists) {
          selectedProducts = state.selectedProducts.map(p =>
            p.product.itemId === product.itemId ? { ...p, quantity } : p
          );
        } else {
          selectedProducts = [...state.selectedProducts, { product, quantity }];
        }
      }
      const subtotalProducts = selectedProducts.reduce(
        (sum, p) => sum + p.product.price * p.quantity,
        0
      );
      return { ...state, selectedProducts, subtotalProducts };
    }
    case 'SET_VOUCHER':
      return { ...state, voucher: action.payload.voucher, voucherCode: action.payload.code, discountAmount: action.payload.discount };
    case 'CLEAR_VOUCHER':
      return { ...state, voucher: null, voucherCode: '', discountAmount: 0 };
    case 'CONFIRM_FOOD':
      return { ...state, step: 6, totalAmount: state.subtotalTickets + state.subtotalProducts - state.discountAmount };
    case 'SET_ORDER':
      return { ...state, order: action.payload };
    case 'RESET':
      return { ...initialState };
    default:
      return state;
  }
}

export function BookingProvider({ children }) {
  const [state, dispatch] = useReducer(bookingReducer, initialState);
  // Timer Effect
  useEffect(() => {
    let interval;
    if (state.isTimerActive && state.timeLeft > 0) {
      interval = setInterval(() => {
        dispatch({ type: 'TICK_TIMER' });
      }, 1000);
    } else if (state.isTimerActive && state.timeLeft === 0) {
      alert('Hết thời gian giữ ghế! Vui lòng thực hiện lại từ đầu.');
      dispatch({ type: 'RESET' });
    }
    return () => clearInterval(interval);
  }, [state.isTimerActive, state.timeLeft]);

  const setBookingFlow = useCallback((flow) => dispatch({ type: 'SET_BOOKING_FLOW', payload: flow }), []);
  const selectCinema = useCallback((cinema) => dispatch({ type: 'SELECT_CINEMA', payload: cinema }), []);
  const selectMovie = useCallback((movie) => dispatch({ type: 'SELECT_MOVIE', payload: movie }), []);
  const selectMovieFirst = useCallback((movie) => dispatch({ type: 'SELECT_MOVIE_FIRST', payload: movie }), []);
  const selectCinemaForMovie = useCallback((cinema) => dispatch({ type: 'SELECT_CINEMA_FOR_MOVIE', payload: cinema }), []);
  const selectShowDate = useCallback((date) => dispatch({ type: 'SELECT_SHOWDATE', payload: date }), []);
  const selectShowtime = useCallback((showtime, hall) => dispatch({ type: 'SELECT_SHOWTIME', payload: { showtime, hall } }), []);
  const toggleSeat = useCallback((seat) => dispatch({ type: 'TOGGLE_SEAT', payload: seat }), []);
  const confirmSeats = useCallback(() => dispatch({ type: 'CONFIRM_SEATS' }), []);
  const setProductQty = useCallback((product, quantity) => dispatch({ type: 'SET_PRODUCT_QTY', payload: { product, quantity } }), []);
  const setVoucher = useCallback((voucher, code, discount) => dispatch({ type: 'SET_VOUCHER', payload: { voucher, code, discount } }), []);
  const clearVoucher = useCallback(() => dispatch({ type: 'CLEAR_VOUCHER' }), []);
  const confirmFood = useCallback(() => dispatch({ type: 'CONFIRM_FOOD' }), []);
  const setOrder = useCallback((order) => dispatch({ type: 'SET_ORDER', payload: order }), []);
  const setStep = useCallback((step) => dispatch({ type: 'SET_STEP', payload: step }), []);
  const reset = useCallback(() => dispatch({ type: 'RESET' }), []);

  return (
    <BookingContext.Provider
      value={{
        ...state,
        setBookingFlow,
        selectCinema,
        selectMovie,
        selectMovieFirst,
        selectCinemaForMovie,
        selectShowDate,
        selectShowtime,
        toggleSeat,
        confirmSeats,
        setProductQty,
        setVoucher,
        clearVoucher,
        confirmFood,
        setOrder,
        setStep,
        reset,
      }}
    >
      {children}
    </BookingContext.Provider>
  );
}

export function useBooking() {
  const ctx = useContext(BookingContext);
  if (!ctx) throw new Error('useBooking must be used within BookingProvider');
  return ctx;
}
