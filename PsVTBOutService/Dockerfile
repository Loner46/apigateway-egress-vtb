# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# Base runtime image
FROM 10.200.101.167:80/base-images-sdks/dotnet-aspnet:8.0 AS base
USER root
WORKDIR /app
RUN mkdir -p /app/logs \
    && chmod -R 777 /app/logs
EXPOSE 8080/tcp


# Build stage
FROM 10.200.101.167:80/base-images-sdks/dotnet-sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["PsVTBOutService/PsVTBOutService.csproj", "PsVTBOutService/"]
RUN dotnet restore "./PsVTBOutService/PsVTBOutService.csproj"
COPY . .
WORKDIR "/src/PsVTBOutService"
RUN dotnet build "./PsVTBOutService.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Publish stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./PsVTBOutService.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Final runtime stage
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY Certs/ /app/Certs/
# Каталог логов создаётся и делается доступным для записи в RUNTIME (после монтирования тома),
# иначе права bind-mount с хоста перекрывают build-time chmod и запись логов падает по правам.
ENTRYPOINT ["/bin/sh", "-c", "mkdir -p /app/logs && chmod -R 0777 /app/logs 2>/dev/null || true; exec dotnet PsVTBOutService.dll"]
