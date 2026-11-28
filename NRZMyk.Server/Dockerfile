#See https://aka.ms/containerfastmode to understand how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS base
#RUN apt-get -yqq update && apt-get -yqq install libgdiplus

WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /src
# Copy only the project sources required to build NRZMyk.Server to avoid
# inadvertently shipping unrelated files (tests, infra, scripts, secrets, ...)
# into the build context.
COPY ["global.json", "./"]
COPY ["NRZMyk.Server/", "NRZMyk.Server/"]
COPY ["NRZMyk.Client/", "NRZMyk.Client/"]
COPY ["NRZMyk.Services/", "NRZMyk.Services/"]
COPY ["NRZMyk.Components/", "NRZMyk.Components/"]
WORKDIR "/src/NRZMyk.Server"
RUN dotnet build "NRZMyk.Server.csproj" -c Release -o /app/build

FROM build AS publish
# Since .NET 10 the Blazor client no longer takes its environment from the server, it is fixed at publish
# time (Production unless set). The browser tests pass BrowserTests to load the client's appsettings.BrowserTests.json.
ARG CLIENT_ENVIRONMENT
RUN dotnet publish "NRZMyk.Server.csproj" -c Release -o /app/publish ${CLIENT_ENVIRONMENT:+-p:WasmApplicationEnvironmentName=$CLIENT_ENVIRONMENT}
WORKDIR "/app/publish/wwwroot"
RUN version="$(date '+%Y-%m-%d-%H-%M-%S')" && sed -i "s/\${version}/${version}/" index.html

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
# Run as the non-root 'app' user (UID 1654) provided by the chiseled base image
# instead of relying on the default user.
USER $APP_UID
ENTRYPOINT ["dotnet", "NRZMyk.Server.dll"]