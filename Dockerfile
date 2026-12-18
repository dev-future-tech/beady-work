# syntax=docker/dockerfile:1
# Build on the native platform and cross-publish for the target architecture.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /src
COPY global.json Directory.Build.props .editorconfig ./
COPY src/BeadyWork.Web/BeadyWork.Web.csproj src/BeadyWork.Web/
RUN dotnet restore src/BeadyWork.Web/BeadyWork.Web.csproj -a $TARGETARCH
COPY src/ src/
RUN dotnet publish src/BeadyWork.Web/BeadyWork.Web.csproj -c Release -a $TARGETARCH \
    --self-contained false --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
# Kerberos is not used; this stops the PostgreSQL driver looking for its missing library.
ENV PGGSSENCMODE=disable
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "BeadyWork.Web.dll"]
