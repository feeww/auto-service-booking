FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/AutoServiceBooking.Web/AutoServiceBooking.Web.csproj src/AutoServiceBooking.Web/
RUN dotnet restore src/AutoServiceBooking.Web/AutoServiceBooking.Web.csproj
COPY src/AutoServiceBooking.Web/ src/AutoServiceBooking.Web/
RUN dotnet publish src/AutoServiceBooking.Web/AutoServiceBooking.Web.csproj \
    -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "AutoServiceBooking.Web.dll"]
