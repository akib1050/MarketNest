# Builds the MarketNest API. Build context: the backend folder.
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY global.json MarketNest.sln ./
COPY src/MarketNest.Domain/*.csproj src/MarketNest.Domain/
COPY src/MarketNest.Application/*.csproj src/MarketNest.Application/
COPY src/MarketNest.Infrastructure/*.csproj src/MarketNest.Infrastructure/
COPY src/MarketNest.Api/*.csproj src/MarketNest.Api/
RUN dotnet restore src/MarketNest.Api/MarketNest.Api.csproj
COPY src/ src/
RUN dotnet publish src/MarketNest.Api/MarketNest.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app .
# Render routes traffic to port 10000 by default and terminates HTTPS in front of the container.
ENV ASPNETCORE_HTTP_PORTS=10000 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "MarketNest.Api.dll"]
