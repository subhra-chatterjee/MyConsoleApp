# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Restore first so this layer is cached until the project file changes
COPY MyConsoleApp.csproj ./
RUN dotnet restore

# Copy the rest of the source and publish
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

# appsettings.json binds to localhost:5000, which is unreachable from outside a
# container. This env var overrides it so the app listens on all interfaces.
ENV Urls=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

# Run as the built-in non-root user
USER $APP_UID

ENTRYPOINT ["dotnet", "MyConsoleApp.dll"]
