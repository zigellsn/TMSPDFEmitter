FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
RUN mkdir -p /app/temp && chown -R $APP_UID:$APP_UID /app/temp
ENV TMPDIR=/app/temp
USER $APP_UID
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["TMSPDFEmitter.csproj", "."]
COPY ["nuget.config", "."]
RUN dotnet restore "./TMSPDFEmitter.csproj"
COPY . .
WORKDIR "/src"
RUN dotnet build "./TMSPDFEmitter.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./TMSPDFEmitter.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TMSPDFEmitter.dll"]
