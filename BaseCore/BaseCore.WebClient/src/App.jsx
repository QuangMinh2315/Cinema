import { BrowserRouter as Router, Routes, Route, Navigate } from 'react-router-dom';
import React from 'react';
import { AuthProvider, useAuth } from './contexts/AuthContext';
import ProtectedRoute from './components/ProtectedRoute';
import MainLayout from './components/MainLayout';
import Login from './pages/Login';
import Dashboard from './pages/Dashboard';
import Users from './pages/Users';
import AdminMovies from './pages/AdminMovies';
import AdminCinemas from './pages/AdminCinemas';
import CinemaManager from './pages/CinemaManager';
import RevenueReports from './pages/RevenueReports';
import AdminBookings from './pages/AdminBookings';
import AdminConcessions from './pages/AdminConcessions';
import AdminPromotions from './pages/AdminPromotions';
import AdminReviews from './pages/AdminReviews';
import AdminNotifications from './pages/AdminNotifications';
import AdminSystem from './pages/AdminSystem';

const PublicRoute = ({ children }) => {
    const { isAuthenticated, loading } = useAuth();

    if (loading) {
        return (
            <div className="d-flex justify-content-center align-items-center" style={{ height: '100vh' }}>
                <div className="spinner-border text-primary" role="status">
                    <span className="sr-only">Đang tải...</span>
                </div>
            </div>
        );
    }

    if (isAuthenticated) {
        return <Navigate to="/" replace />;
    }

    return children;
};

function AppRoutes() {
    return (
        <Routes>
            <Route
                path="/login"
                element={
                    <PublicRoute>
                        <Login />
                    </PublicRoute>
                }
            />
            <Route
                path="/"
                element={
                    <ProtectedRoute>
                        <MainLayout>
                            <Dashboard />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/manager"
                element={
                    <ProtectedRoute managerOnly={true}>
                        <MainLayout>
                            <CinemaManager />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/manager/showtimes"
                element={
                    <ProtectedRoute managerOnly={true}>
                        <MainLayout>
                            <CinemaManager section="showtimes" />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/manager/halls"
                element={
                    <ProtectedRoute managerOnly={true}>
                        <MainLayout>
                            <CinemaManager section="halls" />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/manager/ticket-prices"
                element={
                    <ProtectedRoute managerOnly={true}>
                        <MainLayout>
                            <CinemaManager section="ticket-prices" />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/admin/movies"
                element={
                    <ProtectedRoute adminOnly={true}>
                        <MainLayout>
                            <AdminMovies />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/admin/cinemas"
                element={
                    <ProtectedRoute adminOnly={true}>
                        <MainLayout>
                            <AdminCinemas />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/admin/revenue"
                element={
                    <ProtectedRoute adminOnly={true}>
                        <MainLayout>
                            <RevenueReports />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/admin/bookings"
                element={
                    <ProtectedRoute adminOnly={true}>
                        <MainLayout>
                            <AdminBookings />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/admin/concessions"
                element={
                    <ProtectedRoute adminOnly={true}>
                        <MainLayout>
                            <AdminConcessions />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/admin/promotions"
                element={
                    <ProtectedRoute adminOnly={true}>
                        <MainLayout>
                            <AdminPromotions />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/admin/reviews"
                element={
                    <ProtectedRoute adminOnly={true}>
                        <MainLayout>
                            <AdminReviews />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/admin/notifications"
                element={
                    <ProtectedRoute adminOnly={true}>
                        <MainLayout>
                            <AdminNotifications />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/admin/system"
                element={
                    <ProtectedRoute adminOnly={true}>
                        <MainLayout>
                            <AdminSystem />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route
                path="/users"
                element={
                    <ProtectedRoute adminOnly={true}>
                        <MainLayout>
                            <Users />
                        </MainLayout>
                    </ProtectedRoute>
                }
            />
            <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
    );
}

function App() {
    return (
        <Router>
            <AuthProvider>
                <AppRoutes />
            </AuthProvider>
        </Router>
    );
}

export default App;
