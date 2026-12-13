FROM node:24.15.0-bookworm-slim AS build
WORKDIR /site
COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY index.html tsconfig*.json vite.config.* ./
COPY src/ ./src/
COPY public/ ./public/
RUN npm run build

FROM nginx:1.28.0-alpine
COPY --from=build /site/dist/ /usr/share/nginx/html/
