# ЛР6: образ для розгортання Beauty Salon API на Railway
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/BeautySalon.Api/BeautySalon.Api.csproj src/BeautySalon.Api/
RUN dotnet restore src/BeautySalon.Api/BeautySalon.Api.csproj
COPY src/ src/
RUN dotnet publish src/BeautySalon.Api/BeautySalon.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
# Railway передає PORT; локально — 8080
ENV PORT=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "BeautySalon.Api.dll"]
