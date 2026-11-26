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
COPY ["src/Backend/Domain/LE.Domain/LE.Domain.csproj", "src/Backend/Domain/LE.Domain/"]
COPY ["src/Backend/Application/LE.Application/LE.Application.csproj", "src/Backend/Application/LE.Application/"]
COPY ["src/Backend/Infrastructure/LE.Infrastructure/LE.Infrastructure.csproj", "src/Backend/Infrastructure/LE.Infrastructure/"]
COPY ["src/Backend/Persistence/LE.Persistence/LE.Persistence.csproj", "src/Backend/Persistence/LE.Persistence/"]
COPY ["src/Backend/Api/LE.Api/LE.Api.csproj", "src/Backend/Api/LE.Api/"]

RUN dotnet restore "src/Backend/Api/LE.Api/LE.Api.csproj"

COPY ["src/Shared/", "src/Shared/"]
COPY ["src/Backend/", "src/Backend/"]

RUN dotnet publish "src/Backend/Api/LE.Api/LE.Api.csproj" \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    -p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "LE.Api.dll"]
