FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /source
COPY global.json ./
COPY src/ ./src/
RUN dotnet restore src/HospedajeVargas.Api/HospedajeVargas.Api.csproj --locked-mode
RUN dotnet publish src/HospedajeVargas.Api/HospedajeVargas.Api.csproj -c Release --no-restore -o /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 ASPNETCORE_ENVIRONMENT=Production
COPY --from=build /out/ ./
COPY docker-entrypoint.sh /usr/local/bin/hv-entrypoint
USER root
RUN chmod 0555 /usr/local/bin/hv-entrypoint && mkdir -p /data/media /data/keyring && chown -R app:app /data
USER app
EXPOSE 8080
ENTRYPOINT ["/usr/local/bin/hv-entrypoint"]
