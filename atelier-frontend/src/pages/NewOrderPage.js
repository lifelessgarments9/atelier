import React, { useRef, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { api } from '../api';
import './NewOrderPage.css';

export default function NewOrderPage({ services, profile, onOrder }) {
    const [params] = useSearchParams();
    const [ids, setIds] = useState(() => {
        const id = Number(params.get('service'));
        return services.some(service => service.id === id) ? [id] : [];
    });
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState('');
    const submission = useRef(null);
    const inFlight = useRef(false);
    const navigate = useNavigate();
    const total = services.filter(service => ids.includes(service.id))
        .reduce((sum, service) => sum + service.price, 0);

    async function send(event) {
        event.preventDefault();
        if (inFlight.current || ids.length === 0) return;
        const form = new FormData(event.currentTarget);
        const phone = form.get('phone').trim().replace(/[\s()-]/g, '');
        if (!/^\+?[0-9]{10,15}$/.test(phone)) {
            setError('Введите телефон от 10 до 15 цифр.');
            return;
        }
        const order = {
            firstName: form.get('firstName').trim(), lastName: form.get('lastName').trim(),
            phone, serviceIds: ids,
        };
        if (!order.firstName) {
            setError('Введите имя.');
            return;
        }
        const key = JSON.stringify(order);
        if (submission.current?.key !== key) {
            submission.current = { key, requestId: window.crypto.randomUUID() };
        }
        inFlight.current = true;
        setSaving(true);
        setError('');
        try {
            await api('/orders', { method: 'POST', body: { ...order, requestId: submission.current.requestId } });
            onOrder(order);
            navigate('/profile', { state: { created: true }, replace: true });
        } catch (failure) {
            setError(failure.message);
        } finally {
            inFlight.current = false;
            setSaving(false);
        }
    }

    return (
        <main className="new-order-page">
            <div className="container">
                <Link className="back-btn" to="/profile">← В профиль</Link>
                <h1>Новый заказ</h1>
                <form onSubmit={send}>
                    <fieldset disabled={saving} className="services-step">
                        <legend>Услуги</legend>
                        {services.length === 0 && <p>В каталоге пока нет услуг.</p>}
                        {services.map(service => (
                            <label key={service.id} className="item">
                                <input type="checkbox" checked={ids.includes(service.id)} onChange={event => {
                                    const checked = event.target.checked;
                                    setIds(previous => checked ? [...previous, service.id] : previous.filter(id => id !== service.id));
                                }} />
                                <span>{service.name}</span>
                                <span>{service.price.toLocaleString('ru-RU')} ₽</span>
                            </label>
                        ))}
                    </fieldset>
                    <fieldset disabled={saving} className="info-step">
                        <legend>Контакты</legend>
                        <label className="form-group">Имя
                            <input name="firstName" defaultValue={profile.firstName || ''} autoComplete="given-name" maxLength={120} required />
                        </label>
                        <label className="form-group">Фамилия
                            <input name="lastName" defaultValue={profile.lastName || ''} autoComplete="family-name" maxLength={120} />
                        </label>
                        <label className="form-group">Телефон
                            <input name="phone" type="tel" defaultValue={profile.phone || ''} autoComplete="tel" required />
                        </label>
                    </fieldset>
                    <p>Предварительная сумма {total.toLocaleString('ru-RU')} ₽</p>
                    {error && <p role="alert">{error}</p>}
                    <button className="btn-primary" disabled={saving || ids.length === 0}>
                        {saving ? 'Отправляем…' : 'Отправить заказ'}
                    </button>
                </form>
            </div>
        </main>
    );
}
