# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY backend/Directory.Build.props backend/
COPY backend/Salvia.slnx backend/
COPY backend/src/Salvia.Domain/Salvia.Domain.csproj backend/src/Salvia.Domain/
COPY backend/src/Salvia.Application/Salvia.Application.csproj backend/src/Salvia.Application/
COPY backend/src/Salvia.Infrastructure/Salvia.Infrastructure.csproj backend/src/Salvia.Infrastructure/
COPY backend/src/Salvia.Api/Salvia.Api.csproj backend/src/Salvia.Api/

RUN dotnet restore backend/src/Salvia.Api/Salvia.Api.csproj

COPY backend/src/ backend/src/
RUN dotnet publish backend/src/Salvia.Api/Salvia.Api.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Salvia.Api.dll"]
