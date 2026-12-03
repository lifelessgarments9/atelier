-- Optional catalog for local testing. Review services and prices before publication.
INSERT INTO services (name, price, description, modelfile, previewfile)
SELECT catalog.* FROM (VALUES
    ('Вечернее платье', 5000.00, 'Пошив по индивидуальным меркам', 'black.fbx', '8.png'),
    ('Костюм', 7000.00, 'Индивидуальный пошив костюма', 'stylish.fbx', '9.png'),
    ('Ремонт одежды', 1500.00, 'Подгонка и ремонт одежды', NULL, '10.png'),
    ('Детская одежда', 3000.00, 'Пошив по индивидуальным меркам', '01.fbx', '11.png')
) AS catalog(name, price, description, modelfile, previewfile)
WHERE NOT EXISTS (SELECT 1 FROM services);
