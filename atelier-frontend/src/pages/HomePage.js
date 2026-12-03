import React from 'react';
import { useNavigate } from 'react-router-dom';
import { servicePreview } from '../media';
import img1 from '../images/IMG_5789.jpg';

// Секция заголовка с картинкой-оверлеем — переиспользуется для «Услуги» и «Портфолио»
function SectionHeader({ imgSrc, imgStyle, title }) {
    return (
        <div style={{ position: 'relative', marginBottom: '40px' }}>
            <img src={imgSrc} alt="" style={imgStyle} />
            <h2 className="section-title" style={{ position: 'relative', zIndex: 1, marginTop: '190px' }}>{title}</h2>
        </div>
    );
}

const SERVICES_IMG_STYLE = {
    width: '290px',
    height: '290px',
    position: 'absolute',
    top: '-290px',
    left: '50%',
    transform: 'translateX(-50%)',
    zIndex: 2,
};

const PORTFOLIO_IMG_STYLE = {
    width: '350px',
    height: '350px',
    position: 'absolute',
    top: '-270px',
    left: '50%',
    transform: 'translateX(-50%)',
    pointerEvents: 'none',
    userSelect: 'none',
    zIndex: 2,
};

const FOOTER_SECTIONS = [
    {
        title: 'Atelier Studio',
        items: ['Профессиональные услуги пошива и ремонта одежды'],
    },
    {
        title: 'Контакты',
        items: ['+7 (799) 268-15-45', 'hello@atelier.ru', 'Москва, ул. Полярная, 11б'],
    },
    {
        title: 'Часы работы',
        items: ['Пн-Пт: 9:00 - 20:00', 'Сб-Вс: 10:00 - 18:00'],
    },
];



function HomePage({ services, portfolio, onNavClick, catalogStatus }) {
    const navigate = useNavigate();

    return (
        <div>
            {/* Hero */}
            <section className="hero" id="hero">
                <div className="hero-content">
                    <h1 className="hero-title">Atelier Studio</h1>
                    <p className="hero-description">Пошив и ремонт одежды</p>
                </div>
                <div style={{ width: '100%', textAlign: 'center' }}>
                    <div className="hero-image">
                        <img src={img1} alt="лого" />
                    </div>
                    <button
                        className="service-btn"
                        onClick={() => onNavClick('services')}
                        style={{ marginTop: '20px' }}
                    >
                        Посмотреть услуги
                    </button>
                </div>
            </section>

            {/* Услуги */}
            <section id="services" className="services-section">
                <div className="container" style={{ position: 'relative', textAlign: 'center' }}>
                    <SectionHeader imgSrc="/ui/11.png" imgStyle={SERVICES_IMG_STYLE} title="Услуги" />
                    <div className="services-grid">
                        {catalogStatus}
                        {services?.length === 0 && <p>Каталог пока пуст.</p>}
                        {services?.map(service => (
                            <div key={service.id} className="service-card">
                                <div className="service-preview">
                                    {servicePreview(service) && <img src={servicePreview(service)} alt={service.name} loading="lazy" />}
                                    <div className="service-overlay">
                                        <button
                                            className="service-btn"
                                            onClick={() => navigate(`/model/${service.id}`)}
                                        >
                                            Подробнее
                                        </button>
                                    </div>
                                </div>
                                <h3 className="service-name">{service.name}</h3>
                                <p className="service-description">{service.description}</p>
                            </div>
                        ))}
                    </div>
                </div>
            </section>

            <div className="divider" />

            {/* Портфолио */}
            <section id="portfolio" className="portfolio-section">
                <div className="container">
                    <SectionHeader imgSrc="/ui/1з.png" imgStyle={PORTFOLIO_IMG_STYLE} title="Портфолио" />
                    <div className="portfolio-grid">
                        {portfolio.map(item => (
                            <div key={item.id} className="portfolio-card">
                                <div className="portfolio-preview">
                                    <img src={item.preview} alt={item.name} loading="lazy" />
                                    <div className="portfolio-overlay">
                                        <span className="portfolio-name">{item.name}</span>
                                    </div>
                                </div>
                            </div>
                        ))}
                    </div>
                </div>
            </section>

            {/* Подвал */}
            <footer id="footer" className="footer">
                <div className="container">
                    <div className="footer-content">
                        {FOOTER_SECTIONS.map(({ title, items }) => (
                            <div key={title} className="footer-section">
                                <h4>{title}</h4>
                                {items.map(item => <p key={item}>{item}</p>)}
                            </div>
                        ))}
                    </div>
                    <div className="footer-bottom">
                        <p>&copy; ателье</p>
                    </div>
                </div>
            </footer>
        </div>
    );
}

export default HomePage;