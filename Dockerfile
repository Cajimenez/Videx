# ── Build stage ───────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and restore
COPY ["Videx.API/Videx.API.csproj", "Videx.API/"]
COPY ["Videx.Application/Videx.Application.csproj", "Videx.Application/"]
COPY ["Videx.Domain/Videx.Domain.csproj", "Videx.Domain/"]
COPY ["Videx.Infrastructure/Videx.Infrastructure.csproj", "Videx.Infrastructure/"]
RUN dotnet restore "Videx.API/Videx.API.csproj"

# Copy everything and build
COPY . .
WORKDIR "/src/Videx.API"
RUN dotnet build "Videx.API.csproj" -c Release -o /app/build

# ── Publish stage ──────────────────────────────────────────────────────────────
FROM build AS publish
RUN dotnet publish "Videx.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ── Runtime stage ──────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
# Install FFmpeg for H.265 → H.264 on-the-fly transcoding
RUN apt-get update && apt-get install -y --no-install-recommends ffmpeg && rm -rf /var/lib/apt/lists/*
EXPOSE 8080
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Videx.API.dll"]
