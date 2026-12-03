export class ApiError extends Error {
    constructor(status, message) {
        super(message);
        this.status = status;
    }
}

export async function api(path, { method = 'GET', body, signal } = {}) {
    const response = await fetch('/api' + path, {
        method,
        signal,
        credentials: 'same-origin',
        headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
        body: body === undefined ? undefined : JSON.stringify(body),
    });
    const data = response.headers.get('content-type')?.includes('json') ? await response.json() : null;
    if (!response.ok) {
        const validation = data?.errors && Object.values(data.errors).flat()[0];
        const fallback = response.status === 429 ? 'Слишком много попыток. Попробуйте через минуту.'
            : response.status === 401 ? 'Войдите в аккаунт.' : 'Запрос не выполнен. Попробуйте ещё раз.';
        throw new ApiError(response.status, data?.message || data?.detail || validation || fallback);
    }
    return data;
}
