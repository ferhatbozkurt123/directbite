FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["Gateway/DirectBite.ApiGateway/DirectBite.ApiGateway.csproj", "Gateway/DirectBite.ApiGateway/"]
RUN dotnet restore "Gateway/DirectBite.ApiGateway/DirectBite.ApiGateway.csproj"
COPY . .
WORKDIR "/src/Gateway/DirectBite.ApiGateway"
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY Frontend/RestaurantNode /app/wwwroot
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000
ENTRYPOINT ["dotnet", "DirectBite.ApiGateway.dll"]
