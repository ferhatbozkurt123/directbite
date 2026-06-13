FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["Services/DirectBite.Notification/DirectBite.Notification.csproj", "Services/DirectBite.Notification/"]
COPY ["Shared/DirectBite.Shared.Contracts/DirectBite.Shared.Contracts.csproj", "Shared/DirectBite.Shared.Contracts/"]
RUN dotnet restore "Services/DirectBite.Notification/DirectBite.Notification.csproj"
COPY . .
WORKDIR "/src/Services/DirectBite.Notification"
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 5004
ENV ASPNETCORE_URLS=http://+:5004
ENTRYPOINT ["dotnet", "DirectBite.Notification.dll"]
