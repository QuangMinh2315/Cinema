import { useState } from 'react';
import { BookingProvider, useBooking } from '../../context/BookingContext';
import { useAuth } from '../../context/AuthContext';
import BookingStepper from '../../components/BookingStepper/BookingStepper';
import CinemaSelect from '../../components/Steps/CinemaSelect/CinemaSelect';
import MovieSelect from '../../components/Steps/MovieSelect/MovieSelect';
import ShowtimeSelect from '../../components/Steps/ShowtimeSelect/ShowtimeSelect';
import SeatSelect from '../../components/Steps/SeatSelect/SeatSelect';
import FoodSelect from '../../components/Steps/FoodSelect/FoodSelect';
import Invoice from '../../components/Steps/Invoice/Invoice';
import LoginGateModal from '../../components/LoginGateModal/LoginGateModal';
import './BookingPage.css';

function BookingContent() {
  const { step } = useBooking();
  const { isLoggedIn } = useAuth();
  const [showLoginModal, setShowLoginModal] = useState(false);

  // If step >= 3 and user is NOT logged in, show login gate
  const needsLogin = step >= 3 && !isLoggedIn;

  const renderStep = () => {
    // Show login modal overlay when trying to access step 3+ without login
    if (needsLogin) {
      return (
        <>
          <LoginGateModal
            onClose={() => setShowLoginModal(false)}
          />
        </>
      );
    }

    switch (step) {
      case 1: return <CinemaSelect />;
      case 2: return <MovieSelect />;
      case 3: return <ShowtimeSelect />;
      case 4: return <SeatSelect />;
      case 5: return <FoodSelect />;
      case 6: return <Invoice />;
      default: return <CinemaSelect />;
    }
  };

  return (
    <div className="booking-page" id="booking-page">
      <div className="booking-page__container container">
        <BookingStepper />
        <div className="booking-page__step" key={needsLogin ? 'login-gate' : step}>
          {renderStep()}
        </div>
      </div>
    </div>
  );
}

export default function BookingPage() {
  return (
    <BookingProvider>
      <BookingContent />
    </BookingProvider>
  );
}
