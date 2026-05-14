import React, { useEffect, useState } from 'react';
import { cinemaLookupApi, movieApi } from '../services/api';

const emptyMovie = {
    title: '',
    titleEn: '',
    countryId: '',
    durationMins: 90,
    releaseDate: '',
    endDate: '',
    ageRating: 'P',
    status: 'coming_soon',
    synopsis: '',
    director: '',
    castMembers: '',
    language: '',
    subtitle: '',
    posterUrl: '',
    bannerUrl: '',
    trailerUrl: '',
    imdbRating: '',
    genreIds: [],
};

const toDateInput = (value) => value ? value.substring(0, 10) : '';
const getItems = (data) => data?.items || data?.data || data || [];
const movieStatusOptions = [
    { value: 'coming_soon', label: 'Sắp chiếu' },
    { value: 'now_showing', label: 'Đang chiếu' },
    { value: 'ended', label: 'Đã kết thúc' },
];
const getMovieStatusLabel = (value) => movieStatusOptions.find((status) => status.value === value)?.label || value || '-';
const getMoviePosterUrl = (movie) => movie?.posterUrl || movie?.poster_url || movie?.PosterUrl || movie?.imageUrl || '';

const MoviePoster = ({ movie }) => {
    const [imageError, setImageError] = useState(false);
    const posterUrl = getMoviePosterUrl(movie);

    if (!posterUrl || imageError) {
        return (
            <div
                className="d-inline-flex align-items-center justify-content-center bg-light border rounded text-muted"
                style={{ width: '58px', height: '78px' }}
                title="Chưa có ảnh phim"
            >
                <i className="fas fa-film"></i>
            </div>
        );
    }

    return (
        <img
            src={posterUrl}
            alt={movie?.title ? `Ảnh phim ${movie.title}` : 'Ảnh phim'}
            className="border rounded"
            style={{ width: '58px', height: '78px', objectFit: 'cover', backgroundColor: '#f8f9fa' }}
            onError={() => setImageError(true)}
        />
    );
};

const AdminMovies = () => {
    const [movies, setMovies] = useState([]);
    const [lookups, setLookups] = useState({ genres: [], countries: [] });
    const [keyword, setKeyword] = useState('');
    const [status, setStatus] = useState('');
    const [loading, setLoading] = useState(true);
    const [showModal, setShowModal] = useState(false);
    const [editingMovie, setEditingMovie] = useState(null);
    const [formData, setFormData] = useState(emptyMovie);
    const [posterPreviewError, setPosterPreviewError] = useState(false);
    const [error, setError] = useState('');

    useEffect(() => {
        loadLookups();
        loadMovies();
    }, []);

    const loadLookups = async () => {
        try {
            const response = await cinemaLookupApi.getAll();
            setLookups({
                genres: response.data?.genres || [],
                countries: response.data?.countries || [],
            });
        } catch (err) {
            console.error('Failed to load movie lookups:', err);
        }
    };

    const loadMovies = async () => {
        setLoading(true);
        try {
            const response = await movieApi.getAll({
                keyword: keyword || undefined,
                status: status || undefined,
                page: 1,
                pageSize: 100,
            });
            setMovies(getItems(response.data));
        } catch (err) {
            console.error('Failed to load movies:', err);
        } finally {
            setLoading(false);
        }
    };

    const openModal = async (movie = null) => {
        setError('');
        setEditingMovie(movie);
        setPosterPreviewError(false);

        if (movie) {
            let genreIds = [];
            try {
                const response = await movieApi.getById(movie.movieId || movie.id);
                genreIds = response.data?.genreIds || [];
            } catch (err) {
                console.error('Failed to load movie details:', err);
            }

            setFormData({
                title: movie.title || '',
                titleEn: movie.titleEn || '',
                countryId: movie.countryId || '',
                durationMins: movie.durationMins || 90,
                releaseDate: toDateInput(movie.releaseDate),
                endDate: toDateInput(movie.endDate),
                ageRating: movie.ageRating || 'P',
                status: movie.status || 'coming_soon',
                synopsis: movie.synopsis || '',
                director: movie.director || '',
                castMembers: movie.castMembers || '',
                language: movie.language || '',
                subtitle: movie.subtitle || '',
                posterUrl: movie.posterUrl || '',
                bannerUrl: movie.bannerUrl || '',
                trailerUrl: movie.trailerUrl || '',
                imdbRating: movie.imdbRating || '',
                genreIds,
            });
        } else {
            setFormData(emptyMovie);
        }

        setShowModal(true);
    };

    const closeModal = () => {
        setShowModal(false);
        setEditingMovie(null);
        setError('');
    };

    const handleGenreChange = (genreId, checked) => {
        setFormData((current) => ({
            ...current,
            genreIds: checked
                ? [...current.genreIds, genreId]
                : current.genreIds.filter((id) => id !== genreId),
        }));
    };

    const handlePosterLinkChange = (e) => {
        setPosterPreviewError(false);
        setFormData({ ...formData, posterUrl: e.target.value });
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError('');

        const payload = {
            ...formData,
            countryId: formData.countryId ? Number(formData.countryId) : null,
            durationMins: Number(formData.durationMins),
            releaseDate: formData.releaseDate || null,
            endDate: formData.endDate || null,
            imdbRating: formData.imdbRating ? Number(formData.imdbRating) : null,
        };

        try {
            if (editingMovie) {
                await movieApi.update(editingMovie.movieId || editingMovie.id, payload);
            } else {
                await movieApi.create(payload);
            }

            closeModal();
            loadMovies();
        } catch (err) {
            setError(err.response?.data?.message || 'Lưu phim thất bại');
        }
    };

    const handleDelete = async (movie) => {
        if (!window.confirm(`Xóa phim "${movie.title}"?`)) return;

        try {
            await movieApi.delete(movie.movieId || movie.id);
            loadMovies();
        } catch (err) {
            setError(err.response?.data?.message || 'Xóa phim thất bại');
        }
    };

    return (
        <div className="content-wrapper">
            <div className="content-header">
                <div className="container-fluid">
                    <h1 className="m-0">Quản lý phim</h1>
                </div>
            </div>

            <section className="content">
                <div className="container-fluid">
                    {error && !showModal && <div className="alert alert-warning">{error}</div>}
                    <div className="card">
                        <div className="card-header">
                            <div className="row">
                                <div className="col-md-8">
                                    <form className="form-inline" onSubmit={(e) => { e.preventDefault(); loadMovies(); }}>
                                        <input className="form-control mr-2 mb-2" value={keyword} onChange={(e) => setKeyword(e.target.value)} placeholder="Tìm phim..." />
                                        <select className="form-control mr-2 mb-2" value={status} onChange={(e) => setStatus(e.target.value)}>
                                            <option value="">Tất cả trạng thái</option>
                                            {movieStatusOptions.map((option) => (
                                                <option key={option.value} value={option.value}>{option.label}</option>
                                            ))}
                                        </select>
                                        <button className="btn btn-primary mb-2" type="submit">
                                            <i className="fas fa-search"></i> Tìm kiếm
                                        </button>
                                    </form>
                                </div>
                                <div className="col-md-4 text-right">
                                    <button className="btn btn-success" onClick={() => openModal()}>
                                        <i className="fas fa-plus"></i> Thêm phim
                                    </button>
                                </div>
                            </div>
                        </div>
                        <div className="card-body">
                            {loading ? (
                                <div className="text-center py-5"><div className="spinner-border text-primary"></div></div>
                            ) : (
                                <div className="table-responsive">
                                    <table className="table table-bordered table-striped">
                                        <thead>
                                            <tr>
                                                <th style={{ width: '86px' }}>Ảnh</th>
                                                <th>Phim</th>
                                                <th>Thời lượng</th>
                                                <th>Ngày chiếu</th>
                                                <th>Phân loại</th>
                                                <th>Trạng thái</th>
                                                <th style={{ width: '90px' }}>Thao tác</th>
                                            </tr>
                                        </thead>
                                        <tbody>
                                            {movies.length === 0 ? (
                                                <tr><td colSpan="7" className="text-center">Không tìm thấy phim</td></tr>
                                            ) : movies.map((movie) => (
                                                <tr key={movie.movieId || movie.id}>
                                                    <td className="text-center align-middle">
                                                        <MoviePoster movie={movie} />
                                                    </td>
                                                    <td className="align-middle">
                                                        <strong>{movie.title}</strong>
                                                        <div className="text-muted small">{movie.director || movie.titleEn}</div>
                                                    </td>
                                                    <td className="align-middle">{movie.durationMins} phút</td>
                                                    <td className="align-middle">{toDateInput(movie.releaseDate) || '-'}</td>
                                                    <td className="align-middle">{movie.ageRating || '-'}</td>
                                                    <td className="align-middle"><span className="badge badge-info">{getMovieStatusLabel(movie.status)}</span></td>
                                                    <td className="align-middle">
                                                        <button className="btn btn-sm btn-info" onClick={() => openModal(movie)}>
                                                            <i className="fas fa-edit"></i>
                                                        </button>
                                                        <button className="btn btn-sm btn-danger ml-1" onClick={() => handleDelete(movie)}>
                                                            <i className="fas fa-trash"></i>
                                                        </button>
                                                    </td>
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
                                </div>
                            )}
                        </div>
                    </div>
                </div>
            </section>

            {showModal && (
                <div className="modal d-block" tabIndex="-1" style={{ backgroundColor: 'rgba(0,0,0,.5)' }}>
                  <div className="modal-dialog modal-xl" style={{ marginTop: '20px' }}>
                        <div className="modal-content">
                            <form onSubmit={handleSubmit}>
                                <div className="modal-header">
                                    <h5 className="modal-title">{editingMovie ? 'Cập nhật phim' : 'Thêm phim'}</h5>
                                    <button type="button" className="close" onClick={closeModal}>&times;</button>
                                </div>
                                <div className="modal-body" style={{ maxHeight: '70vh', overflowY: 'auto' }}>
                                    {error && <div className="alert alert-danger">{error}</div>}
                                    <div className="row">
                                        <div className="col-md-6 form-group">
                                            <label>Tên phim</label>
                                            <input className="form-control" value={formData.title} onChange={(e) => setFormData({ ...formData, title: e.target.value })} required />
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Tên tiếng Anh</label>
                                            <input className="form-control" value={formData.titleEn} onChange={(e) => setFormData({ ...formData, titleEn: e.target.value })} />
                                        </div>
                                        <div className="col-md-3 form-group">
                                            <label>Quốc gia</label>
                                            <select className="form-control" value={formData.countryId} onChange={(e) => setFormData({ ...formData, countryId: e.target.value })}>
                                                <option value="">Chọn quốc gia</option>
                                                {lookups.countries.map((country) => (
                                                    <option key={country.countryId} value={country.countryId}>{country.countryName}</option>
                                                ))}
                                            </select>
                                        </div>
                                        <div className="col-md-3 form-group">
                                            <label>Thời lượng</label>
                                            <input type="number" className="form-control" value={formData.durationMins} onChange={(e) => setFormData({ ...formData, durationMins: e.target.value })} required />
                                        </div>
                                        <div className="col-md-3 form-group">
                                            <label>Ngày phát hành</label>
                                            <input type="date" className="form-control" value={formData.releaseDate} onChange={(e) => setFormData({ ...formData, releaseDate: e.target.value })} />
                                        </div>
                                        <div className="col-md-3 form-group">
                                            <label>Ngày kết thúc</label>
                                            <input type="date" className="form-control" value={formData.endDate} onChange={(e) => setFormData({ ...formData, endDate: e.target.value })} />
                                        </div>
                                        <div className="col-md-3 form-group">
                                            <label>Phân loại</label>
                                            <input className="form-control" value={formData.ageRating} onChange={(e) => setFormData({ ...formData, ageRating: e.target.value })} />
                                        </div>
                                        <div className="col-md-3 form-group">
                                            <label>Trạng thái</label>
                                            <select className="form-control" value={formData.status} onChange={(e) => setFormData({ ...formData, status: e.target.value })}>
                                                {movieStatusOptions.map((option) => (
                                                    <option key={option.value} value={option.value}>{option.label}</option>
                                                ))}
                                            </select>
                                        </div>
                                        <div className="col-md-3 form-group">
                                            <label>Ngôn ngữ</label>
                                            <input className="form-control" value={formData.language} onChange={(e) => setFormData({ ...formData, language: e.target.value })} />
                                        </div>
                                        <div className="col-md-3 form-group">
                                            <label>IMDb</label>
                                            <input type="number" step="0.1" className="form-control" value={formData.imdbRating} onChange={(e) => setFormData({ ...formData, imdbRating: e.target.value })} />
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Đạo diễn</label>
                                            <input className="form-control" value={formData.director} onChange={(e) => setFormData({ ...formData, director: e.target.value })} />
                                        </div>
                                        <div className="col-md-6 form-group">
                                            <label>Diễn viên</label>
                                            <input className="form-control" value={formData.castMembers} onChange={(e) => setFormData({ ...formData, castMembers: e.target.value })} />
                                        </div>
                                           <div className="col-md-6 form-group">
                                               <label>Link ảnh phim</label>
                                               <input type="url" className="form-control" value={formData.posterUrl} onChange={handlePosterLinkChange} placeholder="Dán link ảnh poster phim" />
                                               <small className="form-text text-muted">Dùng link ảnh trực tiếp như .jpg, .png hoặc .webp.</small>
                                               {formData.posterUrl && !posterPreviewError && (
                                                   <div className="mt-2 border rounded p-2 bg-light" style={{ maxWidth: '180px' }}>
                                                       <img
                                                           src={formData.posterUrl}
                                                           alt="Xem trước ảnh phim"
                                                           style={{ width: '100%', height: '220px', objectFit: 'cover', borderRadius: '4px' }}
                                                           onError={() => setPosterPreviewError(true)}
                                                       />
                                                   </div>
                                               )}
                                               {formData.posterUrl && posterPreviewError && (
                                                   <small className="form-text text-danger">Không hiển thị được ảnh từ link này.</small>
                                               )}
                                           </div>
                                           <div className="col-md-6 form-group">
                                               <label>Link trailer</label>
                                               <input type="url" className="form-control" value={formData.trailerUrl} onChange={(e) => setFormData({ ...formData, trailerUrl: e.target.value })} placeholder="Dán link trailer" />
                                           </div>
                                        <div className="col-md-12 form-group">
                                            <label>Thể loại</label>
                                            <div>
                                                {lookups.genres.map((genre) => (
                                                    <label className="mr-3" key={genre.genreId}>
                                                        <input type="checkbox" className="mr-1" checked={formData.genreIds.includes(genre.genreId)} onChange={(e) => handleGenreChange(genre.genreId, e.target.checked)} />
                                                        {genre.genreName}
                                                    </label>
                                                ))}
                                            </div>
                                        </div>
                                        <div className="col-md-12 form-group">
                                            <label>Tóm tắt</label>
                                            <textarea className="form-control" rows="3" value={formData.synopsis} onChange={(e) => setFormData({ ...formData, synopsis: e.target.value })}></textarea>
                                        </div>
                                    </div>
                                </div>
                                <div className="modal-footer">
                                    <button type="button" className="btn btn-secondary" onClick={closeModal}>Đóng</button>
                                    <button type="submit" className="btn btn-primary">Lưu</button>
                                </div>
                            </form>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
};

export default AdminMovies;
