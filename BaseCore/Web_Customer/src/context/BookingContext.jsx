import { createContext, useContext, useReducer, useCallback, useEffect, useRef } from 'react';
import { showtimeApi } from '../services/api';
import { useAuth } from './AuthContext';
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
  sessionId: null,
};

function bookingReducer(state, action) {
  switch (action.type) {
    case 'SET_STEP':
      return { ...state, step: action.payload };
    case 'SET_SESSION_ID':
      return { ...state, sessionId: action.payload };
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
        subtotalTickets: 0,
        subtotalProducts: 0,
        discountAmount: 0,
        totalAmount: 0,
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
        selectedProducts: [],
        voucher: null,
        voucherCode: '',
        subtotalTickets: 0,
        subtotalProducts: 0,
        discountAmount: 0,
        totalAmount: 0,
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
        subtotalTickets: 0,
        subtotalProducts: 0,
        discountAmount: 0,
        totalAmount: 0,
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
        selectedProducts: [],
        voucher: null,
        voucherCode: '',
        subtotalTickets: 0,
        subtotalProducts: 0,
        discountAmount: 0,
        totalAmount: 0,
      };
    case 'SELECT_SHOWDATE':
      return {
        ...state,
        showDate: action.payload,
        showtime: null,
        hall: null,
        selectedSeats: [],
        selectedProducts: [],
        voucher: null,
        voucherCode: '',
        subtotalTickets: 0,
        subtotalProducts: 0,
        discountAmount: 0,
        totalAmount: 0,
        timeLeft: 600,
        isTimerActive: false
      };
    case 'SELECT_SHOWTIME':
      return {
        ...state,
        showtime: action.payload.showtime,
        hall: action.payload.hall,
        step: 4,
        selectedSeats: [],
        selectedProducts: [],
        voucher: null,
        voucherCode: '',
        subtotalTickets: 0,
        subtotalProducts: 0,
        discountAmount: 0,
        totalAmount: 0,
        timeLeft: 600,
        isTimerActive: false,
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
        voucher: null,
        voucherCode: '',
        discountAmount: 0,
        totalAmount: 0,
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
      return {
        ...state,
        selectedProducts,
        subtotalProducts,
        voucher: null,
        voucherCode: '',
        discountAmount: 0,
        totalAmount: 0
      };
    }
    case 'SET_VOUCHER':
      return { ...state, voucher: action.payload.voucher, voucherCode: action.payload.code, discountAmount: action.payload.discount };
    case 'CLEAR_VOUCHER':
      return { ...state, voucher: null, voucherCode: '', discountAmount: 0 };
    case 'CONFIRM_FOOD':
      return {
        ...state,
        step: 6,
        totalAmount: Math.max(0, state.subtotalTickets + state.subtotalProducts - state.discountAmount)
      };
    case 'SET_ORDER':
      return { ...state, order: action.payload };
    case 'REMOVE_SEATS': {
      const seatIdsToRemove = action.payload; // Array of seat IDs
      const selectedSeats = state.selectedSeats.filter(s => !seatIdsToRemove.includes(s.seatId));
      const subtotalTickets = selectedSeats.reduce((sum, s) => sum + (s.finalPrice || 0), 0);
      return {
        ...state,
        selectedSeats,
        subtotalTickets,
        isTimerActive: selectedSeats.length > 0
      };
    }
    case 'RESET_TIMER':
      return { ...state, timeLeft: 600, isTimerActive: false };
    case 'RESET':
      return { ...initialState };
    default:
      return state;
  }
}

export function BookingProvider({ children }) {
  const { user } = useAuth();
  const [state, dispatch] = useReducer(bookingReducer, initialState);

  const setSessionId = useCallback((id) => dispatch({ type: 'SET_SESSION_ID', payload: id }), []);

  const unlockSeats = useCallback(async () => {
    if (state.sessionId && state.showtime) {
      try {
        const userId = user?.userId ?? user?.UserId ?? 1;
        await showtimeApi.unlockSeats(state.showtime.showtimeId, {
          userId,
          sessionId: state.sessionId
        });
        dispatch({ type: 'SET_SESSION_ID', payload: null });
      } catch (err) {
        console.error('[BookingContext] Unlock failed:', err);
      }
    }
  }, [state.sessionId, state.showtime, user]);

  const removeSeats = useCallback((seatIds) => dispatch({ type: 'REMOVE_SEATS', payload: seatIds }), []);
  const reset = useCallback(() => {
    unlockSeats();
    dispatch({ type: 'RESET' });
  }, [unlockSeats]);

  const sessionIdRef = useRef(state.sessionId);
  const showtimeIdRef = useRef(state.showtime?.showtimeId);

  useEffect(() => {
    sessionIdRef.current = state.sessionId;
    showtimeIdRef.current = state.showtime?.showtimeId;
  }, [state.sessionId, state.showtime]);

  useEffect(() => {
    return () => {
      // Unmount cleanup: unlock seats if we leave the booking page while they are locked
      if (sessionIdRef.current && showtimeIdRef.current) {
        const userId = user?.userId || user?.UserId || 1;
        showtimeApi.unlockSeats(showtimeIdRef.current, {
          userId,
          sessionId: sessionIdRef.current
        }).catch(err => console.error('[BookingContext] Unmount unlock failed:', err));
      }
    };
  }, [user]);

  // Timer Effect
  useEffect(() => {
    let interval;
    if (state.isTimerActive && state.timeLeft > 0) {
      interval = setInterval(() => {
        dispatch({ type: 'TICK_TIMER' });
      }, 1000);
    } else if (state.isTimerActive && state.timeLeft === 0) {
      alert('Hết thời gian giữ ghế! Vui lòng thực hiện lại từ đầu.');
      unlockSeats();
      reset();
    }
    return () => clearInterval(interval);
  }, [state.isTimerActive, state.timeLeft, reset]);

  const setBookingFlow = useCallback((flow) => {
    if (state.sessionId) unlockSeats();
    dispatch({ type: 'RESET_TIMER' });
    dispatch({ type: 'SET_BOOKING_FLOW', payload: flow });
  }, [state.sessionId, unlockSeats]);

  const selectCinema = useCallback((cinema) => {
    if (state.sessionId) unlockSeats();
    dispatch({ type: 'RESET_TIMER' });
    dispatch({ type: 'SELECT_CINEMA', payload: cinema });
  }, [state.sessionId, unlockSeats]);

  const selectMovie = useCallback((movie) => {
    if (state.sessionId) unlockSeats();
    dispatch({ type: 'RESET_TIMER' });
    dispatch({ type: 'SELECT_MOVIE', payload: movie });
  }, [state.sessionId, unlockSeats]);

  const selectMovieFirst = useCallback((movie) => {
    if (state.sessionId) unlockSeats();
    dispatch({ type: 'RESET_TIMER' });
    dispatch({ type: 'SELECT_MOVIE_FIRST', payload: movie });
  }, [state.sessionId, unlockSeats]);

  const selectCinemaForMovie = useCallback((cinema) => {
    if (state.sessionId) unlockSeats();
    dispatch({ type: 'RESET_TIMER' });
    dispatch({ type: 'SELECT_CINEMA_FOR_MOVIE', payload: cinema });
  }, [state.sessionId, unlockSeats]);

  const selectShowDate = useCallback((date) => {
    if (state.sessionId) unlockSeats();
    dispatch({ type: 'RESET_TIMER' });
    dispatch({ type: 'SELECT_SHOWDATE', payload: date });
  }, [state.sessionId, unlockSeats]);

  const selectShowtime = useCallback((showtime, hall) => {
    if (state.sessionId) unlockSeats();
    dispatch({ type: 'RESET_TIMER' });
    dispatch({ type: 'SELECT_SHOWTIME', payload: { showtime, hall } });
  }, [state.sessionId, unlockSeats]);
  const toggleSeat = useCallback((seat) => dispatch({ type: 'TOGGLE_SEAT', payload: seat }), []);
  const confirmSeats = useCallback(() => dispatch({ type: 'CONFIRM_SEATS' }), []);
  const setProductQty = useCallback((product, quantity) => dispatch({ type: 'SET_PRODUCT_QTY', payload: { product, quantity } }), []);
  const setVoucher = useCallback((voucher, code, discount) => dispatch({ type: 'SET_VOUCHER', payload: { voucher, code, discount } }), []);
  const clearVoucher = useCallback(() => dispatch({ type: 'CLEAR_VOUCHER' }), []);
  const confirmFood = useCallback(() => dispatch({ type: 'CONFIRM_FOOD' }), []);
  const setOrder = useCallback((order) => dispatch({ type: 'SET_ORDER', payload: order }), []);
  const setStep = useCallback((step) => {
    // If we have a sessionId (seats are locked) and we are going back to step 4 or earlier
    if (state.sessionId && step <= 4) {
      unlockSeats();
      dispatch({ type: 'RESET_TIMER' });
    }
    dispatch({ type: 'SET_STEP', payload: step });
  }, [state.sessionId, unlockSeats]);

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
        removeSeats,
        confirmSeats,
        setProductQty,
        setVoucher,
        clearVoucher,
        confirmFood,
        setOrder,
        setStep,
        setSessionId,
        unlockSeats,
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
