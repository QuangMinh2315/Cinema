import { useState, useEffect } from 'react';
import { Link } from 'react-router-dom';
import { movieApi, promotionApi } from '../../services/api';
import './HomePage.css';

export default function HomePage() {
  const [nowShowing, setNowShowing] = useState([]);
  const [comingSoon, setComingSoon] = useState([]);
  const [promotions, setPromotions] = useState([]);
  const [loading, setLoading] = useState(true);
  const [heroIndex, setHeroIndex] = useState(0);

  useEffect(() => {
    Promise.all([
      movieApi.getAll({ status: 'now_showing', pageSize: 8 }),
      movieApi.getAll({ status: 'coming_soon', pageSize: 8 }),
      promotionApi.getAll().catch(() => []),
    ])
      .then(([ns, cs, promos]) => {
        setNowShowing(ns.items || []);
        setComingSoon(cs.items || []);
        setPromotions(Array.isArray(promos) ? promos : []);
      })
      .catch(console.error)
      .finally(() => setLoading(false));
  }, []);

  // Auto-rotate hero banner
  useEffect(() => {
    if (nowShowing.length <= 1) return;
    const timer = setInterval(() => {
      setHeroIndex(prev => (prev + 1) % Math.min(nowShowing.length, 5));
    }, 5000);
    return () => clearInterval(timer);
  }, [nowShowing]);

  const heroMovies = nowShowing.slice(0, 5);
  const heroMovie = heroMovies[heroIndex];

  const formatPrice = (p) => new Intl.NumberFormat('vi-VN').format(p) + 'đ';

  return (
    <div className="home" id="home-page">
      {/* Hero Banner */}
      <section className="hero" id="hero-banner">
        {heroMovie ? (
          <div className="hero__slide" key={heroMovie.id}>
            <div
              className="hero__bg"
              style={{ backgroundImage: heroMovie.bannerUrl ? `url(${heroMovie.bannerUrl})` : heroMovie.posterUrl ? `url(${heroMovie.posterUrl})` : 'none' }}
            />
            <div className="hero__overlay" />
            <div className="hero__content container">
              <div className="hero__info">
                {heroMovie.rated && <span className="hero__rated">{heroMovie.rated}</span>}
                <h1 className="hero__title">{heroMovie.title}</h1>
                {heroMovie.originalTitle && (
                  <p className="hero__original-title">{heroMovie.originalTitle}</p>
                )}
                <div className="hero__meta">
                  {heroMovie.durationMin && <span>⏱ {heroMovie.durationMin} phút</span>}
                  {heroMovie.imdbRating && <span>⭐ {Number(heroMovie.imdbRating).toFixed(1)}</span>}
                  {heroMovie.country && <span>🌍 {heroMovie.country}</span>}
                </div>
                {heroMovie.synopsis && (
                  <p className="hero__synopsis">{heroMovie.synopsis.substring(0, 200)}...</p>
                )}
                <div className="hero__actions">
                  <Link to="/booking" className="hero__btn hero__btn--primary">
                    🎟️ Đặt vé ngay
                  </Link>
                  {heroMovie.trailerUrl && (
                    <a href={heroMovie.trailerUrl} target="_blank" rel="noopener noreferrer" className="hero__btn hero__btn--secondary">
                      ▶ Xem trailer
                    </a>
                  )}
                </div>
              </div>
              {heroMovie.posterUrl && (
                <div className="hero__poster-wrapper">
                  <img src={heroMovie.posterUrl} alt={heroMovie.title} className="hero__poster" />
                </div>
              )}
            </div>
          </div>
        ) : (
          <div className="hero__empty">
            <div className="hero__overlay" />
            <div className="hero__content container">
              <div className="hero__info">
                <h1 className="hero__title">Chào mừng đến CineVerse</h1>
                <p className="hero__synopsis">Hệ thống đặt vé xem phim trực tuyến hàng đầu Việt Nam</p>
                <Link to="/booking" className="hero__btn hero__btn--primary">
                  🎟️ Đặt vé ngay
                </Link>
              </div>
            </div>
          </div>
        )}

        {heroMovies.length > 1 && (
          <div className="hero__dots">
            {heroMovies.map((_, i) => (
              <button
                key={i}
                className={`hero__dot ${i === heroIndex ? 'hero__dot--active' : ''}`}
                onClick={() => setHeroIndex(i)}
                aria-label={`Slide ${i + 1}`}
              />
            ))}
          </div>
        )}
      </section>

      {/* Quick Booking */}
      <section className="home-quick container" id="quick-booking">
        <Link to="/booking" className="home-quick__card">
          <div className="home-quick__icon">🏛️</div>
          <div>
            <h3>Đặt vé theo rạp</h3>
            <p>Chọn rạp gần bạn nhất</p>
          </div>
          <span className="home-quick__arrow">→</span>
        </Link>
        <Link to="/movies" className="home-quick__card">
          <div className="home-quick__icon">🎬</div>
          <div>
            <h3>Xem phim đang chiếu</h3>
            <p>Khám phá phim hot nhất</p>
          </div>
          <span className="home-quick__arrow">→</span>
        </Link>
        <Link to="/promotions" className="home-quick__card">
          <div className="home-quick__icon">🎁</div>
          <div>
            <h3>Khuyến mãi hot</h3>
            <p>Ưu đãi đặc biệt hôm nay</p>
          </div>
          <span className="home-quick__arrow">→</span>
        </Link>
      </section>

      {/* Now Showing */}
      <section className="home-section container" id="now-showing-section">
        <div className="home-section__header">
          <h2 className="section-title">Phim đang chiếu</h2>
          <Link to="/movies" className="home-section__view-all">Xem tất cả →</Link>
        </div>
        {loading ? (
          <div className="home-movie-grid">
            {[1, 2, 3, 4].map(i => (
              <div key={i}>
                <div className="skeleton" style={{ paddingTop: '150%', borderRadius: 16 }} />
                <div className="skeleton" style={{ height: 16, marginTop: 10, width: '70%' }} />
              </div>
            ))}
          </div>
        ) : (
          <div className="home-movie-grid">
            {nowShowing.map(movie => (
              <MovieCard key={movie.id} movie={movie} />
            ))}
          </div>
        )}
      </section>

      {/* Coming Soon */}
      <section className="home-section container" id="coming-soon-section">
        <div className="home-section__header">
          <h2 className="section-title">Phim sắp chiếu</h2>
          <Link to="/movies" className="home-section__view-all">Xem tất cả →</Link>
        </div>
        {loading ? (
          <div className="home-movie-grid">
            {[1, 2, 3, 4].map(i => (
              <div key={i}>
                <div className="skeleton" style={{ paddingTop: '150%', borderRadius: 16 }} />
                <div className="skeleton" style={{ height: 16, marginTop: 10, width: '70%' }} />
              </div>
            ))}
          </div>
        ) : comingSoon.length > 0 ? (
          <div className="home-movie-grid">
            {comingSoon.map(movie => (
              <MovieCard key={movie.id} movie={movie} />
            ))}
          </div>
        ) : (
          <p className="home-section__empty">Chưa có phim sắp chiếu</p>
        )}
      </section>

      {/* Promotions */}
      {promotions.length > 0 && (
        <section className="home-section container" id="promotions-section">
          <div className="home-section__header">
            <h2 className="section-title">Khuyến mãi</h2>
            <Link to="/promotions" className="home-section__view-all">Xem tất cả →</Link>
          </div>
          <div className="home-promo-grid">
            {promotions.slice(0, 4).map(promo => (
              <div key={promo.id} className="home-promo-card" id={`promo-${promo.id}`}>
                {promo.bannerUrl && (
                  <img src={promo.bannerUrl} alt={promo.name} className="home-promo-card__img" />
                )}
                <div className="home-promo-card__body">
                  <h3>{promo.name}</h3>
                  <p>{promo.description}</p>
                  <div className="home-promo-card__meta">
                    <span className="home-promo-card__discount">
                      {promo.type === 'percent' ? `Giảm ${promo.discountValue}%` : `Giảm ${formatPrice(promo.discountValue)}`}
                    </span>
                    <span className="home-promo-card__period">
                      {new Date(promo.endDate).toLocaleDateString('vi-VN')}
                    </span>
                  </div>
                </div>
              </div>
            ))}
          </div>
        </section>
      )}
    </div>
  );
}

function MovieCard({ movie }) {
  const formatDate = (d) => {
    if (!d) return '';
    return new Date(d).toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' });
  };

  return (
    <Link to="/booking" className="home-movie-card" id={`home-movie-${movie.id}`}>
      <div className="home-movie-card__poster">
        {movie.posterUrl ? (
          <img src={movie.posterUrl} alt={movie.title} loading="lazy" />
        ) : (
          <div className="home-movie-card__placeholder">🎬</div>
        )}
        {movie.rated && <span className="home-movie-card__rated">{movie.rated}</span>}
        {movie.imdbRating && (
          <span className="home-movie-card__rating">⭐ {Number(movie.imdbRating).toFixed(1)}</span>
        )}
        <div className="home-movie-card__overlay">
          <span className="home-movie-card__book-btn">🎟️ Đặt vé</span>
        </div>
      </div>
      <div className="home-movie-card__info">
        <h3 className="home-movie-card__title">{movie.title}</h3>
        <div className="home-movie-card__meta">
          <span>⏱ {movie.durationMin}p</span>
          {movie.releaseDate && <span>📅 {formatDate(movie.releaseDate)}</span>}
        </div>
      </div>
    </Link>
  );
}
