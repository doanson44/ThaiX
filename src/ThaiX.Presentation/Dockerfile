FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy solution-level files required for restore (central package management)
COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY ["global.json", "./"]

# Copy project files for layer-cached restore
COPY ["src/ThaiX.Domain/ThaiX.Domain.csproj", "src/ThaiX.Domain/"]
COPY ["src/ThaiX.Application/ThaiX.Application.csproj", "src/ThaiX.Application/"]
COPY ["src/ThaiX.Infrastructure/ThaiX.Infrastructure.csproj", "src/ThaiX.Infrastructure/"]
COPY ["src/ThaiX.Client/ThaiX.Client.csproj", "src/ThaiX.Client/"]
COPY ["src/ThaiX.Presentation/ThaiX.Presentation.csproj", "src/ThaiX.Presentation/"]

RUN dotnet restore "src/ThaiX.Presentation/ThaiX.Presentation.csproj"

# Copy source code (Client & tests excluded via .dockerignore)
COPY ["src/ThaiX.Domain/", "src/ThaiX.Domain/"]
COPY ["src/ThaiX.Application/", "src/ThaiX.Application/"]
COPY ["src/ThaiX.Infrastructure/", "src/ThaiX.Infrastructure/"]
COPY ["src/ThaiX.Client/", "src/ThaiX.Client/"]
COPY ["src/ThaiX.Presentation/", "src/ThaiX.Presentation/"]

# Client-side libs (bootstrap, bootstrap-icons) via LibMan - gitignored, required before build/publish
WORKDIR /src/src/ThaiX.Client
RUN dotnet tool restore && dotnet tool run libman restore

WORKDIR "/src/src/ThaiX.Presentation"
RUN dotnet build "ThaiX.Presentation.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "ThaiX.Presentation.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
USER root
WORKDIR /app

# Chromium (headless shell only) + its OS dependencies, installed with the Playwright driver that ships
# in the NuGet package, so no extra base image is needed. --only-shell requires Headless=true.
ENV PLAYWRIGHT_BROWSERS_PATH=/ms-playwright
COPY --from=build /app/build/.playwright /opt/pw-driver

# Playwright's bundled Node.js requires libatomic.so.1 on Linux.
# Install it before invoking the Playwright CLI; --with-deps handles Chromium dependencies.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libatomic1 \
    && /opt/pw-driver/node/linux-x64/node /opt/pw-driver/package/cli.js install --with-deps --only-shell chromium \
    && rm -rf /opt/pw-driver /var/lib/apt/lists/* /ms-playwright/ffmpeg-*

COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ThaiX.Presentation.dll"]
