import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { cinemaApi, movieApi, showtimeApi, userApi } from '../services/api';
import { useAuth } from '../contexts/AuthContext';

const formatNumber = (value) => Number(value || 0).toLocaleString('vi-VN');

const StatCard = ({ title, value, icon, to, tone, meta }) => {
    const content = (
        <>
            <div>
                <h3>{formatNumber(value)}</h3>
                <p>{title}</p>
                <small>
                    {meta}
                    <i className="fas fa-arrow-right"></i>
                </small>
            </div>
            <span className="admin-stat-icon">
                <i className={`fas ${icon}`}></i>
            </span>
        </>
    );

    const className = `admin-stat-card admin-stat-${tone}`;

    return to ? (
        <Link to={to} className={className}>
            {content}
        </Link>
    ) : (
        <div className={className}>{content}</div>
    );
};

const QuickAction = ({ to, icon, title, description }) => (
    <Link to={to} className="admin-action-card">
        <span className="admin-action-icon">
            <i className={`fas ${icon}`}></i>
        </span>
        <span className="admin-action-text">
            <strong>{title}</strong>
            <span>{description}</span>
        </span>
    </Link>
);

const ScopePanel = ({ title, subtitle, icon, items }) => (
    <div className="admin-panel">
        <div className="admin-panel-header">
            <span className="admin-panel-icon">
                <i className={`fas ${icon}`}></i>
            </span>
            <div>
                <h3>{title}</h3>
                <p>{subtitle}</p>
            </div>
        </div>
        <div className="admin-panel-body">
            <ul className="admin-scope-list">
                {items.map((item) => (
                    <li key={item}>
                        <i className="fas fa-check-circle"></i>
                        <span>{item}</span>
                    </li>
                ))}
            </ul>
        </div>
    </div>
);

const Dashboard = () => {
    const [stats, setStats] = useState({
        movies: 0,
        cinemas: 0,
        todayShowtimes: 0,
        users: 0,
    });
    const [loading, setLoading] = useState(true);
    const [loadWarning, setLoadWarning] = useState('');
    const { isAdmin, isCinemaManager, user } = useAuth();
    const displayName = user?.fullName || user?.name || user?.username || user?.email || 'Quản trị viên';
    const todayLabel = new Intl.DateTimeFormat('vi-VN', {
        weekday: 'long',
        day: '2-digit',
        month: '2-digit',
        year: 'numeric',
    }).format(new Date());

    useEffect(() => {
        loadStats();
    }, []);

    const loadStats = async () => {
        setLoading(true);
        setLoadWarning('');

        const today = new Date().toISOString().substring(0, 10);
        const results = await Promise.allSettled([
            movieApi.getAll({ page: 1, pageSize: 1 }),
            cinemaApi.getAll(),
            showtimeApi.getAll({ date: today }),
            isAdmin() ? userApi.getAll({ page: 1, pageSize: 1 }) : Promise.resolve({ data: { totalCount: 0 } }),
        ]);

        const [moviesRes, cinemasRes, showtimesRes, usersRes] = results;
        const hasFailure = results.some((item) => item.status === 'rejected');

        setStats({
            movies: moviesRes.status === 'fulfilled'
                ? moviesRes.value.data?.totalCount || moviesRes.value.data?.items?.length || moviesRes.value.data?.length || 0
                : 0,
            cinemas: cinemasRes.status === 'fulfilled'
                ? cinemasRes.value.data?.length || cinemasRes.value.data?.items?.length || 0
                : 0,
            todayShowtimes: showtimesRes.status === 'fulfilled'
                ? showtimesRes.value.data?.length || showtimesRes.value.data?.items?.length || 0
                : 0,
            users: usersRes.status === 'fulfilled'
                ? usersRes.value.data?.totalCount || usersRes.value.data?.items?.length || usersRes.value.data?.length || 0
                : 0,
        });

        if (hasFailure) {
            setLoadWarning('Một số chỉ số chưa tải được từ API. Vui lòng kiểm tra backend hoặc kết nối cơ sở dữ liệu.');
        }

        setLoading(false);
    };

    return (
        <div className="content-wrapper">
            <div className="content-header admin-page-header">
                <div className="container-fluid">
                    <div className="admin-page-title">
                        <div>
                            <p className="admin-eyebrow">Bảng điều khiển</p>
                            <h1>Tổng quan vận hành</h1>
                            <span>Xin chào {displayName}, đây là tình hình rạp phim hôm nay.</span>
                        </div>
                        <div className="admin-date-pill">
                            <i className="fas fa-calendar-day"></i>
                            <span>{todayLabel}</span>
                        </div>
                    </div>
                </div>
            </div>

            <section className="content">
                <div className="container-fluid">
                    {loadWarning && <div className="alert alert-warning">{loadWarning}</div>}

                    {loading ? (
                        <div className="admin-loading">
                            <div className="spinner-border text-primary" role="status">
                                <span className="sr-only">Đang tải...</span>
                            </div>
                        </div>
                    ) : (
                        <>
                            <div className="row admin-stat-grid mb-4">
                                <div className="col-xl-3 col-md-6 col-12">
                                    <StatCard
                                        title="Phim"
                                        value={stats.movies}
                                        icon="fa-film"
                                        tone="teal"
                                        to={isAdmin() ? '/admin/movies' : undefined}
                                        meta={isAdmin() ? 'Quản lý danh mục' : 'Đang theo dõi'}
                                    />
                                </div>
                                <div className="col-xl-3 col-md-6 col-12">
                                    <StatCard
                                        title="Chi nhánh rạp"
                                        value={stats.cinemas}
                                        icon="fa-building"
                                        tone="green"
                                        to={isAdmin() ? '/admin/cinemas' : undefined}
                                        meta={isAdmin() ? 'Xem chi nhánh' : 'Đang hoạt động'}
                                    />
                                </div>
                                {isCinemaManager() && (
                                    <div className="col-xl-3 col-md-6 col-12">
                                        <StatCard
                                            title="Lịch chiếu hôm nay"
                                            value={stats.todayShowtimes}
                                            icon="fa-calendar-check"
                                            tone="blue"
                                            to="/manager"
                                            meta="Điều phối lịch"
                                        />
                                    </div>
                                )}
                                {isAdmin() && (
                                    <div className="col-xl-3 col-md-6 col-12">
                                        <StatCard
                                            title="Người dùng"
                                            value={stats.users}
                                            icon="fa-users"
                                            tone="amber"
                                            to="/users"
                                            meta="Phân quyền"
                                        />
                                    </div>
                                )}
                            </div>

                            <div className="row mb-4">
                                <div className="col-xl-8 col-12 mb-4 mb-xl-0">
                                    <div className="admin-panel">
                                        <div className="admin-panel-header">
                                            <span className="admin-panel-icon">
                                                <i className="fas fa-bolt"></i>
                                            </span>
                                            <div>
                                                <h2>Thao tác nhanh</h2>
                                                <p>Mở nhanh các khu vực quản trị thường dùng.</p>
                                            </div>
                                        </div>
                                        <div className="admin-panel-body">
                                            <div className="admin-action-grid">
                                                {isAdmin() && (
                                                    <>
                                                        <QuickAction to="/admin/movies" icon="fa-film" title="Phim" description="Cập nhật thông tin và trạng thái phim" />
                                                        <QuickAction to="/admin/cinemas" icon="fa-building" title="Chi nhánh rạp" description="Quản lý rạp và phòng chiếu" />
                                                        <QuickAction to="/users" icon="fa-user-shield" title="Người dùng" description="Tài khoản, vai trò và phân quyền" />
                                                        <QuickAction to="/admin/bookings" icon="fa-ticket-alt" title="Đặt vé" description="Tra cứu, hủy vé và check-in" />
                                                        <QuickAction to="/admin/concessions" icon="fa-utensils" title="Bắp nước" description="Combo, bắp, nước và snack" />
                                                        <QuickAction to="/admin/promotions" icon="fa-percent" title="Khuyến mãi" description="Mã giảm giá và điều kiện áp dụng" />
                                                        <QuickAction to="/admin/reviews" icon="fa-star" title="Đánh giá" description="Duyệt hiển thị và phản hồi" />
                                                        <QuickAction to="/admin/notifications" icon="fa-bell" title="Thông báo" description="Gửi và theo dõi thông báo" />
                                                        <QuickAction to="/admin/revenue" icon="fa-chart-line" title="Doanh thu" description="Xem báo cáo toàn hệ thống" />
                                                        <QuickAction to="/admin/system" icon="fa-cogs" title="Hệ thống" description="Vai trò và session giữ ghế" />
                                                    </>
                                                )}
                                                {isCinemaManager() && (
                                                    <>
                                                        <QuickAction to="/manager/showtimes" icon="fa-clock" title="Lịch chiếu" description="Tạo và điều chỉnh suất chiếu" />
                                                        <QuickAction to="/manager/ticket-prices" icon="fa-tags" title="Giá vé" description="Thiết lập giá theo giờ và ngày" />
                                                    </>
                                                )}
                                            </div>
                                        </div>
                                    </div>
                                </div>

                                {/* <div className="col-xl-4 col-12">
                                    <div className="admin-panel">
                                        <div className="admin-panel-header">
                                            <span className="admin-panel-icon">
                                                <i className="fas fa-database"></i>
                                            </span> */}
                                            {/* <div>
                                                <h2>Tóm tắt dữ liệu</h2>
                                                <p>Các chỉ số đang hiển thị trên hệ thống.</p>
                                            </div>
                                        </div>
                                        <div className="admin-panel-body">
                                            <div className="admin-health-list">
                                                <div className="admin-health-item">
                                                    <span>Phim đang quản lý</span>
                                                    <strong>{formatNumber(stats.movies)}</strong>
                                                </div>
                                                <div className="admin-health-item">
                                                    <span>Chi nhánh rạp</span>
                                                    <strong>{formatNumber(stats.cinemas)}</strong>
                                                </div>
                                                <div className="admin-health-item">
                                                    <span>Suất chiếu hôm nay</span>
                                                    <strong>{formatNumber(stats.todayShowtimes)}</strong>
                                                </div>
                                                {isAdmin() && (
                                                    <div className="admin-health-item">
                                                        <span>Tài khoản người dùng</span>
                                                        <strong>{formatNumber(stats.users)}</strong>
                                                    </div>
                                                )}
                                            </div> */}
                                        {/* </div>
                                    </div>
                                </div> */}
                            </div>
                        </>
                    )}

                    <div className="row">
                        <div className="col-lg-6 mb-4">
                            <ScopePanel
                                title="Phạm vi Admin"
                                subtitle="Quản trị dữ liệu nền tảng"
                                icon="fa-user-tie"
                                items={[
                                    'Quản lý danh mục phim và thông tin phim.',
                                    'Quản lý chi nhánh rạp và phòng chiếu.',
                                    'Quản lý người dùng và phân quyền.',
                                    'Quản lý đặt vé, bắp nước, khuyến mãi, đánh giá và thông báo.',
                                    'Xem báo cáo doanh thu toàn hệ thống.',
                                ]}
                            />
                        </div>
                        <div className="col-lg-6 mb-4">
                            <ScopePanel
                                title="Phạm vi Quản lý rạp"
                                subtitle="Vận hành lịch chiếu tại rạp"
                                icon="fa-clipboard-list"
                                items={[
                                    'Cập nhật lịch chiếu.',
                                    'Theo dõi trạng thái phòng: hoạt động, đang chiếu, bảo trì.',
                                    'Quản lý giá vé theo khung giờ và loại ngày.',
                                ]}
                            />
                        </div>
                    </div>
                </div>
            </section>
        </div>
    );
};

export default Dashboard;
