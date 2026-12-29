
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/Ecommerce.Api.csproj ./
RUN dotnet restore Ecommerce.Api.csproj

COPY backend/. ./
RUN dotnet publish Ecommerce.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 10000

ENTRYPOINT ["sh", "-c", "dotnet Ecommerce.Api.dll --urls http://0.0.0.0:${PORT:-10000}"]
