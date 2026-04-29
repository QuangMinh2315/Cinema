const API_BASE = '/api';

function getToken() {
  try {
    const data = JSON.parse(localStorage.getItem('cineverse_auth') || '{}');
    return data.token || null;
  } catch { return null; }
}

async function request(endpoint, options = {}) {
  const url = `${API_BASE}${endpoint}`;
  const token = getToken();
  const config = {
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { 'Authorization': `Bearer ${token}` } : {}),
    },
    ...options,
  };

  const response = await fetch(url, config);
  if (!response.ok) {
    const error = await response.json().catch(() => ({ message: 'Network error' }));
    throw new Error(error.message || `HTTP ${response.status}`);
  }
  return response.json();
}

// ===== Auth =====
export const authApi = {
  register: (data) => request('/auth/register', { method: 'POST', body: JSON.stringify(data) }),
  login: (data) => request('/auth/login', { method: 'POST', body: JSON.stringify(data) }),
  getProfile: () => request('/auth/me'),
  updateProfile: (data) => request('/auth/profile', { method: 'PUT', body: JSON.stringify(data) }),
};

// ===== Cinemas =====
export const cinemaApi = {
  getAll: (city) => request(`/cinemas${city ? `?city=${encodeURIComponent(city)}` : ''}`),
  getById: (id) => request(`/cinemas/${id}`),
  getSeats: (hallId) => request(`/cinemas/halls/${hallId}/seats`),
};

// ===== Movies =====
export const movieApi = {
  getAll: (params = {}) => {
    const qs = new URLSearchParams();
    if (params.keyword) qs.set('keyword', params.keyword);
    if (params.status) qs.set('status', params.status);
    if (params.page) qs.set('page', params.page);
    if (params.pageSize) qs.set('pageSize', params.pageSize);
    return request(`/movies?${qs.toString()}`);
  },
  getById: (id) => request(`/movies/${id}`),
};

// ===== Showtimes =====
export const showtimeApi = {
  getAll: (params = {}) => {
    const qs = new URLSearchParams();
    if (params.movieId) qs.set('movieId', params.movieId);
    if (params.cinemaId) qs.set('cinemaId', params.cinemaId);
    if (params.date) qs.set('date', params.date);
    return request(`/showtimes?${qs.toString()}`);
  },
  getById: (id) => request(`/showtimes/${id}`),
};

// ===== Bookings =====
export const bookingApi = {
  create: (data) => request('/bookings', { method: 'POST', body: JSON.stringify(data) }),
  getById: (id) => request(`/bookings/${id}`),
  getByUser: (userId) => request(`/bookings/user/${userId}`),
  addPayment: (id, data) => request(`/bookings/${id}/payments`, { method: 'POST', body: JSON.stringify(data) }),
  cancel: (id, reason) => request(`/bookings/${id}/cancel`, { method: 'POST', body: JSON.stringify({ reason }) }),
};

// ===== Products =====
export const productApi = {
  getAll: (categoryId) => request(`/concessions${categoryId ? `?categoryId=${categoryId}` : ''}`),
};

// ===== Lookups =====
export const lookupApi = {
  getAll: () => request('/cinema-lookups'),
};

// ===== Promotions =====
export const promotionApi = {
  getAll: () => request('/promotions'),
  getVoucher: (code) => request(`/promotions/vouchers/${encodeURIComponent(code)}`),
};

// ===== Users =====
export const userApi = {
  getById: (id) => request(`/cinema-users/${id}`),
  create: (data) => request('/cinema-users', { method: 'POST', body: JSON.stringify(data) }),
};
