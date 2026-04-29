import { BookingProvider, useBooking } from '../../context/BookingContext';
import BookingStepper from '../../components/BookingStepper/BookingStepper';
import CinemaSelect from '../../components/Steps/CinemaSelect/CinemaSelect';
import MovieSelect from '../../components/Steps/MovieSelect/MovieSelect';
import ShowtimeSelect from '../../components/Steps/ShowtimeSelect/ShowtimeSelect';
import SeatSelect from '../../components/Steps/SeatSelect/SeatSelect';
import FoodSelect from '../../components/Steps/FoodSelect/FoodSelect';
import Invoice from '../../components/Steps/Invoice/Invoice';
import './BookingPage.css';

function BookingContent() {
  const { step } = useBooking();

  const renderStep = () => {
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
        <div className="booking-page__step" key={step}>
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
