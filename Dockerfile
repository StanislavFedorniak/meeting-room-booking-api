FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/MeetingRoomBooking.Core/MeetingRoomBooking.Core.csproj src/MeetingRoomBooking.Core/
COPY src/MeetingRoomBooking.Services/MeetingRoomBooking.Services.csproj src/MeetingRoomBooking.Services/
COPY src/MeetingRoomBooking.Data/MeetingRoomBooking.Data.csproj src/MeetingRoomBooking.Data/
COPY src/MeetingRoomBooking.Integrations/MeetingRoomBooking.Integrations.csproj src/MeetingRoomBooking.Integrations/
COPY src/MeetingRoomBooking.Api/MeetingRoomBooking.Api.csproj src/MeetingRoomBooking.Api/
RUN dotnet restore src/MeetingRoomBooking.Api/MeetingRoomBooking.Api.csproj

COPY src/ src/
RUN dotnet publish src/MeetingRoomBooking.Api/MeetingRoomBooking.Api.csproj \
    --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "MeetingRoomBooking.Api.dll"]
