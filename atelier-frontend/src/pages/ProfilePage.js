import React, { useEffect, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { api } from '../api';
import './ProfilePage.css';

const STATUS = {
    New: 'Новый',
    InProgress: 'В работе',
    Ready: 'Готов',
    Issued: 'Выдан',
};

export default function ProfilePage({ profile, onLogout }) {
    const [orders, setOrders] = useState(null);
    const [error, setError] = useState('');
    const [logoutError, setLogoutError] = useState('');
    const [loggingOut, setLoggingOut] = useState(false);
    const location = useLocation();

    useEffect(() => {
        const controller = new AbortController();
        api('/me/orders', { signal: controller.signal }).then(setOrders).catch(failure => {
            if (failure.name !== 'AbortError') setError(failure.message);
        });
        return () => controller.abort();
    }, []);

    async function logout() {
        setLoggingOut(true);
        try {
            await onLogout();
        } catch (failure) {
            setLogoutError(failure.message);
        } finally {
            setLoggingOut(false);
        }
    }

    return (
        <main className="profile-page">
            <div className="profile-container">
                <Link to="/" className="back-btn">← На главную</Link>
                <div className="profile-header">
                    <div className="profile-info">
                        <h1>@{profile.username}</h1>
                        <p>{[profile.firstName, profile.lastName].filter(Boolean).join(' ')}</p>
                        {profile.phone && <p>{profile.phone}</p>}
                    </div>
                    <button className="logout-btn" disabled={loggingOut} onClick={logout}>Выйти</button>
                </div>
                {logoutError && <p role="alert">{logoutError}</p>}
                {location.state?.created && <p role="status">Заказ принят.</p>}
                <Link to="/neworder" className="new-order-btn">Новый заказ</Link>
                {profile.canManageOrders && <p><Link to="/staff">Заказы ателье</Link></p>}
                <h2>Мои заказы</h2>
                {error && <p role="alert">{error}</p>}
                {!orders && !error && <p role="status">Загружаем заказы…</p>}
                {orders?.length === 0 && <p>Заказов пока нет.</p>}
                <div className="orders-list">
                    {orders?.map(order => (
                        <article key={order.id} className="order-card">
                            <h3>Заказ №{order.id}</h3>
                            <p>{order.serviceNames.join(', ')}</p>
                            <p>{STATUS[order.status] || order.status}</p>
                            <p>{order.totalPrice.toLocaleString('ru-RU')} ₽</p>
                            <time dateTime={order.createdAt}>{new Date(order.createdAt).toLocaleDateString('ru-RU')}</time>
                        </article>
                    ))}
                </div>
            </div>
        </main>
    );
}
