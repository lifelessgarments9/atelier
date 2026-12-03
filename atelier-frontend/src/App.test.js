import { render, screen } from '@testing-library/react';
import App from './App';

test('shows the studio and loads the public catalog', async () => {
    const originalFetch = global.fetch;
    global.fetch = jest.fn(async path => {
        const isCatalog = path === '/api/services';
        return {
            ok: isCatalog,
            status: isCatalog ? 200 : 401,
            headers: { get: () => 'application/json' },
            json: async () => isCatalog ? [{ id: 1, name: 'Подгонка одежды', price: 1500 }] : {},
        };
    });
    try {
        render(<App />);
        expect(screen.getByRole('heading', { name: 'Atelier Studio', level: 1 })).toBeInTheDocument();
        expect(await screen.findByText('Подгонка одежды')).toBeInTheDocument();
    } finally {
        global.fetch = originalFetch;
    }
});
