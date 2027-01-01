# Frontend build
FROM node:22-alpine AS web
WORKDIR /web
COPY src/ForexRateAlerter.Web/package*.json ./
RUN npm ci
COPY src/ForexRateAlerter.Web/ ./
# The API serves the built app, so it is called on the same origin
ENV VITE_API_URL=/api
RUN npm run build

# API build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy project files
COPY src/ForexRateAlerter.Api/*.csproj ./ForexRateAlerter.Api/
COPY src/ForexRateAlerter.Core/*.csproj ./ForexRateAlerter.Core/
COPY src/ForexRateAlerter.Infrastructure/*.csproj ./ForexRateAlerter.Infrastructure/

# Restore dependencies
RUN dotnet restore ./ForexRateAlerter.Api/

# Copy source code
COPY src/ ./

# Build application
RUN dotnet publish ./ForexRateAlerter.Api/ -c Release -o out

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/out ./
COPY --from=web /web/dist ./wwwroot

# .NET 8 images listen on 8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "ForexRateAlerter.Api.dll"]
