FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore FlowDay.slnx \
    && dotnet publish src/FlowDay.Agenda.Api/FlowDay.Agenda.Api.csproj -c Release -o /out/agenda --no-restore \
    && dotnet publish src/FlowDay.Mcp/FlowDay.Mcp.csproj -c Release -o /out/mcp --no-restore \
    && dotnet publish src/FlowDay.Agent/FlowDay.Agent.csproj -c Release -o /out/agent --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out/agenda ./agenda
COPY --from=build /out/mcp ./mcp
COPY --from=build /out/agent ./agent
RUN printf '%s\n' \
    '#!/bin/bash' \
    'set -eu' \
    'trap "kill 0" TERM INT' \
    'ASPNETCORE_URLS=http://+:8080 dotnet /app/agenda/FlowDay.Agenda.Api.dll &' \
    'ASPNETCORE_URLS=http://+:8081 dotnet /app/mcp/FlowDay.Mcp.dll &' \
    'ASPNETCORE_URLS=http://+:8082 dotnet /app/agent/FlowDay.Agent.dll &' \
    'wait -n' \
    > /entrypoint.sh && chmod +x /entrypoint.sh
EXPOSE 8080 8081 8082
ENTRYPOINT ["/entrypoint.sh"]
