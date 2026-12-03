import React, { lazy, Suspense, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { servicePreview, modelUrl } from '../media';

const ModelViewer = lazy(() => import('./ModelViewer'));

export default function ModelPage({ services, profile }) {
    const { modelId } = useParams();
    const [openedModel, setOpenedModel] = useState(null);
    const service = services.find(item => item.id === Number(modelId));
    if (!service) return <p role="status">Услуга не найдена.</p>;

    const preview = servicePreview(service);
    const model = modelUrl(service);
    const orderLink = '/neworder?service=' + service.id;

    return (
        <main className="container">
            <Link to="/#services">← К услугам</Link>
            <h1>{service.name}</h1>
            {service.description && <p>{service.description}</p>}
            <p>{service.price.toLocaleString('ru-RU')} ₽</p>
            {preview && <img className="model-preview" src={preview} alt={service.name} />}
            {model && (openedModel === model ? (
                <Suspense fallback={<p role="status">Загружаем просмотрщик…</p>}>
                    <ModelViewer key={model} url={model} />
                </Suspense>
            ) : <button type="button" onClick={() => setOpenedModel(model)}>Посмотреть в 3D</button>)}
            <p><Link className="service-btn" to={profile ? orderLink : '/auth'}
                state={profile ? undefined : { returnTo: orderLink }}>Заказать</Link></p>
        </main>
    );
}
