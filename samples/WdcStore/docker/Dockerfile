# The WdcStore web hosts, built from the repository root (the build context): target "server" is the REST API with the
# WebAssembly app, target "blazor" is Blazor Server, target "remote" is the host of remote views with its screens.
FROM mcr.microsoft.com/dotnet/sdk:11.0.100-resolute AS build
WORKDIR /src
COPY . .
RUN dotnet restore samples/WdcStore/WdcStore.Server/WdcStore.Server.csproj \
 && dotnet restore samples/WdcStore/WdcStore.Blazor/WdcStore.Blazor.csproj \
 && dotnet restore samples/WdcStore/WdcStore.Remote/WdcStore.Remote.csproj

FROM build AS publish-server
RUN dotnet publish samples/WdcStore/WdcStore.Server/WdcStore.Server.csproj -c Release -f net11.0 --no-restore -o /app

FROM build AS publish-blazor
RUN dotnet publish samples/WdcStore/WdcStore.Blazor/WdcStore.Blazor.csproj -c Release -f net11.0 --no-restore -o /app

FROM build AS publish-remote
RUN dotnet publish samples/WdcStore/WdcStore.Remote/WdcStore.Remote.csproj -c Release -f net11.0 --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-resolute AS server
WORKDIR /app
COPY --from=publish-server /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "WdcStore.Server.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-resolute AS blazor
WORKDIR /app
COPY --from=publish-blazor /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "WdcStore.Blazor.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-resolute AS remote
WORKDIR /app
COPY --from=publish-remote /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "WdcStore.Remote.dll"]
