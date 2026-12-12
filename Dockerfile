# syntax=docker/dockerfile:1
FROM node:24.19.0-bookworm-slim AS frontend
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
ENV VITE_API_BASE_URL=/api
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0.400-noble AS backend
WORKDIR /src
COPY Directory.Build.props global.json ./
COPY backend/src/ backend/src/
RUN dotnet restore backend/src/SurenosTours.Api/SurenosTours.Api.csproj
RUN dotnet publish backend/src/SurenosTours.Api/SurenosTours.Api.csproj -c Release --no-restore -o /publish -p:UseAppHost=false
COPY --from=frontend /src/frontend/dist/ /publish/wwwroot/

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble AS runtime
WORKDIR /app
COPY --from=backend --chown=app:app /publish/ ./
COPY --chmod=755 scripts/start-render.sh /app/start-render.sh
ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0 \
    DOTNET_GCHeapHardLimit=0x10000000 \
    DataProtection__KeysPath=/tmp/surenos-keys
USER app
EXPOSE 10000
ENTRYPOINT ["/app/start-render.sh"]
