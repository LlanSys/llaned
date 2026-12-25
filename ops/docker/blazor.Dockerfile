# syntax=docker/dockerfile:1.7

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "."]
COPY ["Directory.Packages.props", "."]
COPY ["global.json", "."]
COPY ["nuget.config", "."]
COPY ["src/Shared/LE.SharedKernel/LE.SharedKernel.csproj", "src/Shared/LE.SharedKernel/"]
COPY ["src/Shared/LE.SharedKernel.Validation/LE.SharedKernel.Validation.csproj", "src/Shared/LE.SharedKernel.Validation/"]
COPY ["src/Frontend/Shared/LE.UI.Rcl/LE.UI.Rcl.csproj", "src/Frontend/Shared/LE.UI.Rcl/"]
COPY ["src/Frontend/Web/LE.UI.Blazor.Client/LE.UI.Blazor.Client.csproj", "src/Frontend/Web/LE.UI.Blazor.Client/"]
COPY ["src/Frontend/Web/LE.UI.Blazor/LE.UI.Blazor.csproj", "src/Frontend/Web/LE.UI.Blazor/"]

RUN dotnet restore "src/Frontend/Web/LE.UI.Blazor/LE.UI.Blazor.csproj"

COPY ["src/Shared/", "src/Shared/"]
COPY ["src/Frontend/", "src/Frontend/"]

RUN dotnet publish "src/Frontend/Web/LE.UI.Blazor/LE.UI.Blazor.csproj" \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    -p:UseAppHost=false

# Static web assets can reference framework files from the SDK package cache.
# Copy them into the runtime image so containerized Blazor can serve /_framework/*.
# Search only the package and SDK folders: a search from / also walks /proc and /sys, where entries can
# vanish mid-search and fail the build.
RUN framework_asset="$(find /root/.nuget/packages /usr/share/dotnet -path '*/_framework/blazor.web.js' -print -quit)" \
    && test -n "$framework_asset" \
    && framework_asset_dir="$(dirname "$framework_asset")" \
    && mkdir -p /app/publish/wwwroot/_framework \
    && cp "$framework_asset_dir"/blazor.web* /app/publish/wwwroot/_framework/

FROM runtime AS final
WORKDIR /app
RUN mkdir -p /var/llaned/dataprotection \
    && chown -R $APP_UID:$APP_UID /var/llaned
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "LE.UI.Blazor.dll"]
