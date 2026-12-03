import React, { useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from '../api';
import './AuthPage.css';

export default function AuthPage({ onLogin }) {
    const [mode, setMode] = useState('login');
    const [registration, setRegistration] = useState(null);
    const [pending, setPending] = useState(false);
    const [error, setError] = useState('');

    function switchMode(nextMode) {
        setMode(nextMode);
        setError('');
        setRegistration(null);
    }

    async function submit(event) {
        event.preventDefault();
        if (pending) return;
        const values = new FormData(event.currentTarget);
        setPending(true);
        setError('');
        try {
            if (registration) {
                await api('/auth/verify', {
                    method: 'POST',
                    body: { challenge: registration.challenge, code: values.get('code') },
                });
                await onLogin();
            } else {
                const password = values.get('password');
                if (mode === 'register' && password !== values.get('confirmPassword')) {
                    setError('Пароли не совпадают.');
                    return;
                }
                const result = await api('/auth/' + mode, {
                    method: 'POST',
                    body: { tgUsername: values.get('username').trim(), password },
                });
                if (mode === 'register') setRegistration(result);
                else await onLogin();
            }
        } catch (failure) {
            setError(failure.message);
        } finally {
            setPending(false);
        }
    }

    return (
        <main className="auth-page">
            <div className="auth-container">
                <Link className="back-btn" to="/">← На главную</Link>
                <div className="auth-tabs">
                    {['login', 'register'].map(tab => (
                        <button key={tab} type="button" disabled={pending}
                            className={mode === tab ? 'tab active' : 'tab'}
                            onClick={() => switchMode(tab)}>
                            {tab === 'login' ? 'Вход' : 'Регистрация'}
                        </button>
                    ))}
                </div>
                <form key={registration ? 'verify' : mode} className="auth-form" onSubmit={submit}>
                    {registration ? (
                        <>
                            <h1>Подтверждение Telegram</h1>
                            <p>Откройте бота, нажмите «Запустить» и введите полученный код.</p>
                            <a className="deep-link" href={registration.deepLink} target="_blank" rel="noreferrer">Открыть Telegram</a>
                            <label>Код из Telegram
                                <input name="code" inputMode="numeric" autoComplete="one-time-code"
                                    maxLength={6} pattern="[0-9]{6}" required />
                            </label>
                        </>
                    ) : (
                        <>
                            <h1>{mode === 'login' ? 'Вход в аккаунт' : 'Создание аккаунта'}</h1>
                            <label>Имя пользователя Telegram
                                <input name="username" autoComplete="username" required pattern="@?[A-Za-z0-9_]{5,32}" />
                            </label>
                            <label>Пароль
                                <input name="password" type="password" required maxLength={72}
                                    aria-describedby={mode === "register" ? "password-hint" : undefined}
                                    autoComplete={mode === 'register' ? 'new-password' : 'current-password'} />
                            </label>
                            {mode === 'register' && (
                                <label>Подтвердите пароль
                                    <small id="password-hint">Новый пароль должен содержать минимум 8 символов.</small>
                                    <input name="confirmPassword" type="password" autoComplete="new-password" required />
                                </label>
                            )}
                        </>
                    )}
                    {error && <p role="alert">{error}</p>}
                    <button className="auth-submit-btn" disabled={pending}>
                        {pending ? 'Подождите…' : registration ? 'Подтвердить' : mode === 'login' ? 'Войти' : 'Продолжить'}
                    </button>
                    {registration && (
                        <button type="button" className="auth-link-btn" disabled={pending}
                            onClick={() => switchMode('register')}>Начать регистрацию заново</button>
                    )}
                </form>
            </div>
        </main>
    );
}
