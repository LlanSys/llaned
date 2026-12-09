# syntax=docker/dockerfile:1.7

# true adds IronPDF and IronQR, with the libraries their Chromium needs. See docs/architecture/document-providers.md.
ARG INCLUDE_IRON_TOOLS=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ARG INCLUDE_IRON_TOOLS
RUN if [ "$INCLUDE_IRON_TOOLS" = "true" ]; then \
      apt-get update \
      && apt-get install -y --no-install-recommends fonts-liberation libasound2t64 libatk-bridge2.0-0t64 libcups2t64 libdrm2 libgbm1 \
        libgdiplus libglib2.0-0t64 libgtk-3-0t64 libnss3 libpango-1.0-0 libxcomposite1 libxdamage1 libxkbcommon0 libxrandr2 libxss1 libxtst6 \
      && rm -rf /var/lib/apt/lists/*; \
     fi

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
ARG INCLUDE_IRON_TOOLS

COPY ["Directory.Build.props", "."]
COPY ["Directory.Packages.props", "."]
COPY ["global.json", "."]
COPY ["nuget.config", "."]
COPY ["src/Shared/LE.SharedKernel/LE.SharedKernel.csproj", "src/Shared/LE.SharedKernel/"]
COPY ["src/Shared/LE.SharedKernel.Validation/LE.SharedKernel.Validation.csproj", "src/Shared/LE.SharedKernel.Validation/"]
COPY ["src/Backend/Domain/LE.Domain/LE.Domain.csproj", "src/Backend/Domain/LE.Domain/"]
COPY ["src/Backend/Application/LE.Application/LE.Application.csproj", "src/Backend/Application/LE.Application/"]
COPY ["src/Backend/Infrastructure/LE.Infrastructure/LE.Infrastructure.csproj", "src/Backend/Infrastructure/LE.Infrastructure/"]
COPY ["src/Backend/Persistence/LE.Persistence/LE.Persistence.csproj", "src/Backend/Persistence/LE.Persistence/"]
COPY ["src/Backend/Api/LE.Api/LE.Api.csproj", "src/Backend/Api/LE.Api/"]

RUN dotnet restore "src/Backend/Api/LE.Api/LE.Api.csproj" -p:IncludeIronTools=$INCLUDE_IRON_TOOLS

COPY ["src/Shared/", "src/Shared/"]
COPY ["src/Backend/", "src/Backend/"]

RUN dotnet publish "src/Backend/Api/LE.Api/LE.Api.csproj" \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    -p:UseAppHost=false \
    -p:IncludeIronTools=$INCLUDE_IRON_TOOLS

# IronPDF ships its Chromium runnable only by its owner, root. Without this, the app's own user hangs on the first PDF.
RUN if [ -d /app/publish/runtimes ]; then chmod -R a+rX /app/publish/runtimes; fi

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "LE.Api.dll"]
