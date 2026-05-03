import { Routes, Route } from 'react-router-dom';
import Header from './components/Header/Header';
import Footer from './components/Footer/Footer';
import HomePage from './pages/HomePage/HomePage';
import BookingPage from './pages/BookingPage/BookingPage';
import MoviesPage from './pages/MoviesPage/MoviesPage';
import PromotionsPage from './pages/PromotionsPage/PromotionsPage';
import LoginPage from './pages/AuthPages/LoginPage';
import RegisterPage from './pages/AuthPages/RegisterPage';
import LoginSuccess from './pages/AuthPages/LoginSuccess';
import './App.css';

function App() {
  return (
    <div className="app">
      <Header />
      <main className="app__main">
        <Routes>
          <Route path="/" element={<HomePage />} />
          <Route path="/booking" element={<BookingPage />} />
          <Route path="/movies" element={<MoviesPage />} />
          <Route path="/promotions" element={<PromotionsPage />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/login-success" element={<LoginSuccess />} />
        </Routes>
      </main>
      <Footer />
    </div>
  );
}

export default App;
