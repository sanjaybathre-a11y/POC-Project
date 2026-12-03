# Built ONCE in CI #2 on develop, then promoted unchanged through DEV, QA, STAGING and PROD.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG VERSION=0.0.0-local
ARG COMMIT=local
WORKDIR /src

# Copy project files first so the restore layer is cached.
COPY CicdPoc.slnx ./
COPY src/CicdPoc.Core/CicdPoc.Core.csproj src/CicdPoc.Core/
COPY src/CicdPoc.Web/CicdPoc.Web.csproj src/CicdPoc.Web/
RUN dotnet restore src/CicdPoc.Web/CicdPoc.Web.csproj

COPY src/ src/
RUN dotnet publish src/CicdPoc.Web/CicdPoc.Web.csproj \
    -c Release -o /app/publish --no-restore \
    -p:UseAppHost=false \
    -p:Version=${VERSION} \
    -p:InformationalVersion=${VERSION}+${COMMIT}

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "CicdPoc.Web.dll"]
