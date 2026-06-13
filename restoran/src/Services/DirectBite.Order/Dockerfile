FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["Services/DirectBite.Order/DirectBite.Order.csproj", "Services/DirectBite.Order/"]
COPY ["Shared/DirectBite.Shared.Contracts/DirectBite.Shared.Contracts.csproj", "Shared/DirectBite.Shared.Contracts/"]
COPY ["Shared/DirectBite.Shared.Protos/DirectBite.Shared.Protos.csproj", "Shared/DirectBite.Shared.Protos/"]
COPY ["Shared/DirectBite.Shared.Protos/catalog.proto", "Shared/DirectBite.Shared.Protos/"]
COPY ["Shared/DirectBite.Shared.Protos/order.proto", "Shared/DirectBite.Shared.Protos/"]
RUN dotnet restore "Services/DirectBite.Order/DirectBite.Order.csproj"
COPY . .
WORKDIR "/src/Services/DirectBite.Order"
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 5003 5013
ENV ASPNETCORE_URLS=http://+:5003
ENTRYPOINT ["dotnet", "DirectBite.Order.dll"]
