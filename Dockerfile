# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

# Copy solution and project files
COPY SemiTest.slnx ./
COPY src/SemiTest.Domain/SemiTest.Domain.csproj src/SemiTest.Domain/
COPY src/SemiTest.Application/SemiTest.Application.csproj src/SemiTest.Application/
COPY src/SemiTest.Infrastructure/SemiTest.Infrastructure.csproj src/SemiTest.Infrastructure/
COPY src/SemiTest.Api/SemiTest.Api.csproj src/SemiTest.Api/

# Restore dependencies
RUN dotnet restore src/SemiTest.Api/SemiTest.Api.csproj

# Copy full source and publish
COPY src/ src/
RUN dotnet publish src/SemiTest.Api/SemiTest.Api.csproj -c Release -o /out

# Stage 2: Runtime Environment
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out ./

# Environment defaults for cloud container hosting
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["dotnet", "SemiTest.Api.dll"]
