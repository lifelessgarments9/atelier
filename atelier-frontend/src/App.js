import './App.css';
import React, { useEffect, useState } from 'react';
import { BrowserRouter as Router, Link, Navigate, Routes, Route, useNavigate, useLocation } from 'react-router-dom';
import { api } from './api';
import AuthPage from './pages/AuthPage';
import ProfilePage from './pages/ProfilePage';
import NewOrderPage from './pages/NewOrderPage';
import HomePage from './pages/HomePage';
import ModelPage from './pages/ModelPage';
import StaffOrdersPage from './pages/StaffOrdersPage';

const PORTFOLIO = [
    { id: 1, name: 'Вечернее платье', preview: '/ui/preview/8.png' },
    { id: 2, name: 'Костюм',          preview: '/ui/preview/9.png' },
    { id: 3, name: 'Ремонт куртки',   preview: '/ui/preview/10.png' },
    { id: 4, name: 'Детская одежда',  preview: '/ui/preview/11.png' },
];

// Конфигурация кнопок навигации
const NAV_BUTTONS = [
    { section: 'hero',      src: '/ui/13.png', alt: 'О нас',     width: 100, height: 80 },
    { section: 'services',  src: '/ui/15.png', alt: 'Услуги',    width: 130, height: 60 },
    { section: 'portfolio', src: '/ui/14.png', alt: 'Портфолио', width: 190, height: 80 },
    { section: 'footer',    src: '/ui/12.png', alt: 'Контакты',  width: 150, height: 70 },
];

function AppContent() {
    const [profile, setProfile] = useState(null);
    const [sessionLoading, setSessionLoading] = useState(true);
    const [sessionError, setSessionError] = useState('');
    const [services, setServices] = useState(null);
    const [catalogError, setCatalogError] = useState('');
    const navigate = useNavigate();
    const location = useLocation();

    useEffect(() => {
        const controller = new AbortController();
        const signal = controller.signal;
        api('/me', { signal }).then(setProfile).catch(error => {
            if (error.status !== 401 && !signal.aborted) setSessionError(error.message);
        }).finally(() => {
            if (!signal.aborted) setSessionLoading(false);
        });
        api('/services', { signal }).then(setServices).catch(error => {
            if (!signal.aborted) setCatalogError(error.message);
        });
        return () => controller.abort();
    }, []);

    useEffect(() => {
        if (location.pathname === '/' && location.hash) {
            document.getElementById(location.hash.slice(1))?.scrollIntoView({ behavior: 'smooth' });
        }
    }, [location]);

    async function handleLogin() {
        const signedInProfile = await api('/me');
        setProfile(signedInProfile);
        setSessionError('');
        const next = location.state?.returnTo;
        navigate(typeof next === 'string' && /^\/(profile|staff|neworder|model\/\d+)(\?|$)/.test(next) ? next : '/profile',
            { replace: true });
    }

    async function handleLogout() {
        await api('/auth/logout', { method: 'POST' });
        setProfile(null);
        navigate('/', { replace: true });
    }

    function handleNavClick(section) {
        if (location.pathname === '/') {
            document.getElementById(section)?.scrollIntoView({ behavior: 'smooth' });
        } else {
            navigate('/#' + section);
        }
    }

    function protectedPage(page) {
        if (sessionLoading) return <p role="status">Проверяем вход…</p>;
        if (sessionError) return <p role="alert">{sessionError}</p>;
        if (!profile) return <Navigate to="/auth" state={{ returnTo: location.pathname + location.search }} replace />;
        return page;
    }

    const catalogStatus = catalogError
        ? <p role="alert">{catalogError}</p>
        : !services ? <p role="status">Загружаем каталог…</p> : null;

    return (
        <div className="app">
            <Header currentUser={profile?.username} onNavClick={handleNavClick} />
            <Routes>
                <Route path="/" element={<HomePage services={services} catalogStatus={catalogStatus} portfolio={PORTFOLIO} onNavClick={handleNavClick} />} />
                <Route path="/auth" element={profile ? <Navigate to="/profile" replace /> : <AuthPage onLogin={handleLogin} />} />
                <Route path="/staff" element={protectedPage(profile?.canManageOrders ? <StaffOrdersPage /> : <Navigate to="/profile" replace />)} />
                <Route path="/profile" element={protectedPage(<ProfilePage profile={profile} onLogout={handleLogout} />)} />
                <Route path="/neworder" element={protectedPage(catalogStatus || (
                    <NewOrderPage services={services} profile={profile}
                        onOrder={({ firstName, lastName, phone }) => setProfile(previous => ({ ...previous, firstName, lastName, phone }))} />
                ))} />
                <Route path="/model/:modelId" element={catalogStatus || <ModelPage services={services} profile={profile} />} />
                <Route path="*" element={<p>Страница не найдена. <Link to="/">На главную</Link></p>} />
            </Routes>
        </div>
    );
}

const NAV_BTN_STYLE = {
    background: 'none',
    border: 'none',
    padding: '0px 4px',
    cursor: 'pointer',
    minWidth: '40px',
};

const LOGO_WRAPPER_STYLE = {
    position: 'relative',
    display: 'inline-flex',
    cursor: 'pointer',
    width: '300px',
    height: '120px',
};

const LOGO_IMG_STYLE = {
    width: '120px',
    height: 'auto',
    pointerEvents: 'auto',
    userSelect: 'none',
};

const LOGO_OVERLAY_STYLE = {
    width: '300px',
    height: 'auto',
    position: 'absolute',
    left: '50%',
    top: '50%',
    transform: 'translate(-8%, -79%)',
    zIndex: 2,
    pointerEvents: 'none',
    userSelect: 'none',
};

const USERNAME_STYLE = {
    position: 'absolute',
    top: '84%',
    left: '88.5%',
    transform: 'translate(-50%, -50%)',
    color: '#495057',
    zIndex: 2,
    maxWidth: '70px',
};

const PROFILE_BTN_STYLE = {
    position: 'relative',
    background: 'none',
    border: 'none',
    padding: '0px 4px',
    cursor: 'pointer',
    minWidth: '40px',
    height: '80px',
};

function Header({ currentUser, onNavClick }) {
    const navigate = useNavigate();

    return (
        <header className="header">
            <div className="header-content">
                <Link className="logo-section" style={LOGO_WRAPPER_STYLE} to="/">
                    <img
                        src="/anim/a.png"
                        alt="Atelier Logo"
                        draggable={false}
                        className="logo"
                        style={LOGO_IMG_STYLE}
                        onContextMenu={(e) => e.preventDefault()}
                    />
                    <div className="logo-section" style={{ position: 'relative', display: 'inline-flex' }}>
                        <img src="/ui/9.png" alt="Atelier Logo" style={LOGO_OVERLAY_STYLE} />
                    </div>
                </Link>

                <nav className="nav">
                    {NAV_BUTTONS.map(({ section, src, alt, width, height }) => (
                        <button
                            key={section}
                            className="nav-link"
                            onClick={() => onNavClick(section)}
                            style={{ ...NAV_BTN_STYLE, height: `${height}px` }}
                        >
                            <img src={src} alt={alt} style={{ width, height, display: 'block' }} />
                        </button>
                    ))}
                </nav>

                <div className="header-actions">
                    {currentUser ? (
                        <div className="user-profile">
                            <span className="username-overlay" style={USERNAME_STYLE}>{currentUser}</span>
                            <button className="profile-btn" style={PROFILE_BTN_STYLE} onClick={() => navigate('/profile')}>
                                <img src="/ui/asasas.png" alt="Профиль" style={{ width: '80px', height: '80px', display: 'block' }} />
                            </button>
                        </div>
                    ) : (
                        <button className="auth-btn" onClick={() => navigate('/auth')}>
                            Войти
                        </button>
                    )}
                </div>
            </div>
        </header>
    );
}

function App() {
    return (
        <Router>
            <AppContent />
        </Router>
    );
}

export default App;