import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from '../api';

const LABELS = { New: 'Новый', InProgress: 'В работе', Ready: 'Готов', Issued: 'Выдан' };
const NEXT = { New: 'InProgress', InProgress: 'Ready', Ready: 'Issued' };

export default function StaffOrdersPage() {
    const [orders, setOrders] = useState(null);
    const [error, setError] = useState('');
    const [saving, setSaving] = useState(null);

    useEffect(() => {
        const controller = new AbortController();
        api('/orders', { signal: controller.signal }).then(setOrders).catch(failure => {
            if (failure.name !== 'AbortError') setError(failure.message);
        });
        return () => controller.abort();
    }, []);

    async function update(order) {
        setSaving(order.id);
        setError('');
        try {
            const updated = await api('/orders/' + order.id + '/status', {
                method: 'PATCH', body: { status: NEXT[order.status] },
            });
            setOrders(previous => previous.map(item => item.id === updated.id ? updated : item));
        } catch (failure) {
            setError(failure.message);
        } finally {
            setSaving(null);
        }
    }

    return <main className="container">
        <Link to="/profile">← В профиль</Link>
        <h1>Заказы ателье</h1>
        {error && <p role="alert">{error}</p>}
        {!orders && !error && <p role="status">Загружаем заказы…</p>}
        {orders?.length === 0 && <p>Заказов пока нет.</p>}
        <div className="orders-list">
            {orders?.map(order => (
                <article key={order.id} className="order-card">
                    <h2>Заказ №{order.id} · {LABELS[order.status] || order.status}</h2>
                    <p>{order.customerName} · <a href={'tel:' + order.phone}>{order.phone}</a></p>
                    <p>{order.serviceNames.join(', ')} · {order.totalPrice.toLocaleString('ru-RU')} ₽</p>
                    {NEXT[order.status] && <button type="button" disabled={saving !== null} onClick={() => update(order)}>
                        {saving === order.id ? 'Сохраняем…' : 'Перевести в «' + LABELS[NEXT[order.status]] + '»'}
                    </button>}
                </article>
            ))}
        </div>
    </main>;
}
