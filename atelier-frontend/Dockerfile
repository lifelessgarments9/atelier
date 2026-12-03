FROM node:22-bookworm-slim AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci --no-audit --no-fund
COPY src/ src/
COPY public/ public/
ARG REACT_APP_MODEL_BASE_URL=/models
ENV REACT_APP_MODEL_BASE_URL=$REACT_APP_MODEL_BASE_URL
ENV GENERATE_SOURCEMAP=false
RUN npm run build

FROM caddy:2-alpine
COPY Caddyfile /etc/caddy/Caddyfile
COPY --from=build /app/build /srv/site
