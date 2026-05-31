FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ProductsService.sln ./
COPY src/Products.Api/Products.Api.csproj src/Products.Api/
COPY src/Products.Application/Products.Application.csproj src/Products.Application/
COPY src/Products.Domain/Products.Domain.csproj src/Products.Domain/
COPY src/Products.Infrastructure/Products.Infrastructure.csproj src/Products.Infrastructure/
RUN dotnet restore src/Products.Api/Products.Api.csproj

COPY src/ src/
RUN dotnet publish src/Products.Api/Products.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Products.Api.dll"]
