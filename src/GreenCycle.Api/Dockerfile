# Stage 1: build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project files pehle, taaki restore cache ho jaye
COPY global.json Directory.Build.props ./
COPY src/GreenCycle.Api/GreenCycle.Api.csproj src/GreenCycle.Api/
COPY src/GreenCycle.Application/GreenCycle.Application.csproj src/GreenCycle.Application/
COPY src/GreenCycle.Domain/GreenCycle.Domain.csproj src/GreenCycle.Domain/
COPY src/GreenCycle.Infrastructure/GreenCycle.Infrastructure.csproj src/GreenCycle.Infrastructure/
COPY src/GreenCycle.ML/GreenCycle.ML.csproj src/GreenCycle.ML/
RUN dotnet restore src/GreenCycle.Api/GreenCycle.Api.csproj

COPY . .
RUN dotnet publish src/GreenCycle.Api -c Release -o /app --no-restore

# Stage 2: run
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# Compose ka health check wget use karta hai
RUN apt-get update \
    && apt-get install -y --no-install-recommends wget \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "GreenCycle.Api.dll"]