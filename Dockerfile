# Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/LittleLeaf.Domain/LittleLeaf.Domain.csproj src/LittleLeaf.Domain/
COPY src/LittleLeaf.Application/LittleLeaf.Application.csproj src/LittleLeaf.Application/
COPY src/LittleLeaf.Infrastructure/LittleLeaf.Infrastructure.csproj src/LittleLeaf.Infrastructure/
COPY src/LittleLeaf.API/LittleLeaf.API.csproj src/LittleLeaf.API/

RUN dotnet restore src/LittleLeaf.API/LittleLeaf.API.csproj

COPY src/ src/

RUN dotnet publish src/LittleLeaf.API/LittleLeaf.API.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development

EXPOSE 8080

COPY --from=build /app/publish .
RUN mkdir -p /app/uploads

ENTRYPOINT ["dotnet", "LittleLeaf.API.dll"]
