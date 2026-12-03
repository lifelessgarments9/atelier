# Atelier Studio

React, ASP.NET Core 10 и PostgreSQL. В Docker Caddy раздаёт сайт, направляет `/api` в API и обслуживает HTTPS на продакшене.

## Локальный запуск в Docker

1. Запустите Docker Desktop в режиме Linux containers.
2. Если `MyApi/.env` ещё нет, скопируйте [шаблон](MyApi/.env.example). Для нового контейнера PostgreSQL задайте `DB_NAME=atelier`, `DB_USERNAME=atelier` и новый `DB_PASSWORD`. Имя `postgres` зарезервировано для администрирования встроенной БД. Настройки Telegram можно добавить позже. Если в пароле есть знак доллара или пробелы, заключите значение в одинарные кавычки в файле окружения.
3. Запустите эти команды в PowerShell из корня проекта.

```powershell
docker compose --env-file MyApi/.env -f compose.yaml -f compose.local.yaml up --build -d
docker compose --env-file MyApi/.env -f compose.yaml -f compose.local.yaml ps -a
Invoke-RestMethod http://localhost:8080/api/health
```

Сайт — [localhost:8080](http://localhost:8080). Контейнер `migrate` должен завершиться с кодом 0. Для проверки оформления на пустой БД загрузите демонстрационный каталог командами ниже.

```powershell
docker compose --env-file MyApi/.env -f compose.yaml -f compose.local.yaml cp MyApi/Data/demo_catalog.sql db:/tmp/demo_catalog.sql
docker compose --env-file MyApi/.env -f compose.yaml -f compose.local.yaml exec -T db sh -c 'psql -v ON_ERROR_STOP=1 -U "$DB_USERNAME" -d "$DB_NAME" -f /tmp/demo_catalog.sql'
```

Для локального pgAdmin добавьте сервер с хостом `127.0.0.1`, портом `5433` и именем БД, пользователем и паролем из `MyApi/.env`. Порт можно переопределить через `PG_LOCAL_PORT`. Изменение пароля в `.env` не меняет пароль уже созданной роли PostgreSQL. Для существующего тома смените пароль роли в PostgreSQL и обновите секрет.

Для остановки используйте `docker compose --env-file MyApi/.env -f compose.yaml -f compose.local.yaml down`. Том с данными сохраняется.

## Проверка Telegram и заказов

Задайте в `MyApi/.env` `BOT_TOKEN`, `BOT_USERNAME` и случайный `BOT_WEBHOOK_SECRET` длиной от 32 символов из букв, цифр, `_` и `-`. Пересоздайте контейнер API через `docker compose up` с теми же файлами. Для локального теста откройте Caddy через публичный HTTPS-туннель и используйте отдельного бота. У Telegram один webhook на бота.

Укажите HTTPS-адрес в команде регистрации webhook.

```powershell
docker compose --env-file MyApi/.env -f compose.yaml -f compose.local.yaml run --rm --no-deps api --set-telegram-webhook https://your-test-host.example
```

- Зарегистрируйтесь на сайте. Откройте ссылку, нажмите «Запустить» в Telegram и введите полученный код на сайте. Обновите страницу и убедитесь, что сессия сохраняется.
- Создайте заказ, заполнив контакты. Откройте следующий заказ и проверьте, что форма подставляет сохранённые значения. Другой аккаунт видит только свои заявки.
- В pgAdmin назначьте роль `Admin` конкретному уже подтверждённому сотруднику. Например, `UPDATE users SET role = 'Admin' WHERE username = 'staff_username' AND isactive AND istelegramverified;`. Сотрудник должен снова войти. В профиле появится ссылка «Заказы ателье», откуда можно менять статусы.
- Выполните `dotnet test Backend.Tests/Backend.Tests.csproj -c Release` с установленным SDK .NET 10. Для React в `atelier-frontend` выполните `npm ci`, `npm run build` и `npm test -- --watchAll=false --runInBand`.
- Если запускаете вне Docker, передайте `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USERNAME`, `DB_PASSWORD` и переменные бота в окружение процесса. ASP.NET Core читает переменные окружения, Compose загружает файл через `--env-file`. Сначала выполните `dotnet run --project MyApi -- --migrate`, затем `dotnet run --project MyApi --launch-profile http`. В другом терминале выполните `npm start` в `atelier-frontend`. Локальный прокси React обращается к API на порту 5041.

## Продакшен и PostgreSQL

Для одного VPS Docker Compose даёт воспроизводимую сборку и единый запуск. Подготовьте DNS домена, откройте порты 80 и 443 и задайте `SITE_DOMAIN` в серверном файле окружения. Caddy получает TLS-сертификат и обслуживает сайт и API на одном домене. PostgreSQL из контейнера доступен только внутри Docker-сети. Серверный файл с секретами должен быть доступен только оператору и Docker Compose. Compose передаёт пароль БД и секреты бота в контейнеры файловыми секретами.

```powershell
docker compose --env-file MyApi/.env -f compose.yaml -f compose.prod.yaml up --build -d
docker compose --env-file MyApi/.env -f compose.yaml -f compose.prod.yaml ps -a
docker compose --env-file MyApi/.env -f compose.yaml -f compose.prod.yaml run --rm --no-deps api --set-telegram-webhook https://atelier.example.com
```

Для уже существующей серверной или управляемой PostgreSQL добавьте `-f compose.external.yaml` **к каждой команде**. Укажите `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USERNAME` и `DB_PASSWORD`. Для внешней БД по умолчанию используется проверка TLS `VerifyFull`. Используйте DNS-имя из сертификата и настройте доверие к CA провайдера при необходимости. Контейнер `migrate` подключится к указанной базе и применит миграции. Роль БД должна владеть таблицами приложения либо иметь права на их изменение.

**pgAdmin — клиент PostgreSQL.** База, которую вы видите в локальном pgAdmin, останется на том сервере, к которому он подключён. Чтобы перенести данные на продакшен, сделайте Backup в pgAdmin или `pg_dump -Fc`, восстановите в отдельную целевую БД через Restore или `pg_restore` и сперва запустите миграции на копии. Для переноса между разными ролями восстанавливайте с параметрами `--no-owner --no-acl` от целевого владельца. Сверьте число пользователей, заказов и услуг. Для доступа к продакшену через pgAdmin используйте VPN, SSH-туннель или приватное подключение провайдера. Для PostgreSQL в Compose можно подключить к серверному запуску также `compose.local.yaml`, чтобы опубликовать БД только на 127.0.0.1 VPS. Затем `ssh -N -L 15433:127.0.0.1:5433 operator@atelier.example.com` откроет порт 15433 на вашем ПК для pgAdmin. Том Docker переживает пересоздание контейнера, резервные копии храните отдельно.

Миграция поддерживает пустую БД и имеющийся SQL-дамп проекта. Она сохраняет данные и останавливается при пустых или дублирующихся Telegram-именах. Даты старой схемы без часового пояса трактуются как UTC. Старые неподтверждённые пользователи могут пройти регистрацию со своим действующим паролем и сохранить историю. Перед реальным релизом замените демонстрационные услуги и цены, проверьте контакты и восстановление резервной копии. Перевыпустите ранее сохранённый в Git токен бота и смените пароль БД.

## 3D-модели

- Храните исходные FBX, Blender-файлы, большие текстуры и архивы отдельно в рабочем хранилище. Для браузера экспортируйте одну оптимизированную `.glb` с внедрёнными текстурами на модель. Используйте стандартные JPEG или PNG внутри GLB. Для Draco и KTX2 понадобятся дополнительные декодеры. Используйте версию в имени файла, например `dress-v2.glb`.
- Для одного VPS положите веб-экспорты в `media/models`. Этот каталог монтируется в Caddy только для чтения. Пропишите имя файла в `services.modelfile`. Для локального запуска без Docker используйте `atelier-frontend/public/models`. Старые FBX тоже поддерживаются.
- Для внешнего хранилища задайте `MODEL_BASE_URL=https://cdn.example.com/models` и пересоберите web-образ. Разрешите на CDN чтение файлов с домена сайта. Храните в БД имя файла, а фотографии размещайте по `/ui/preview/` и указывайте имя в `services.previewfile`. 3D загружается по кнопке. Карточка и оформление доступны с обычным фото даже без WebGL.
