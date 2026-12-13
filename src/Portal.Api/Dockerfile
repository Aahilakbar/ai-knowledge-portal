FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY Portal.Api.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# The upload folder must exist and belong to the app user before a volume is mounted over it.
RUN mkdir -p /data/uploads && chown $APP_UID /data/uploads
USER $APP_UID
ENTRYPOINT ["dotnet", "Portal.Api.dll"]
