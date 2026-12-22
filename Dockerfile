FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY CargoTrack.slnx ./
COPY CargoTrack/CargoTrack.csproj CargoTrack/
COPY CargoTrack.Application/CargoTrack.Application.csproj CargoTrack.Application/
COPY CargoTrack.Domain/CargoTrack.Domain.csproj CargoTrack.Domain/
COPY CargoTrack.Infrastructure/CargoTrack.Infrastructure.csproj CargoTrack.Infrastructure/
RUN dotnet restore CargoTrack/CargoTrack.csproj

COPY . .
RUN dotnet publish CargoTrack/CargoTrack.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "CargoTrack.dll"]
