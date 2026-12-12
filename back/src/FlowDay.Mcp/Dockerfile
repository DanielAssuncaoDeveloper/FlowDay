# Visual Studio Container Tools: https://aka.ms/customizecontainer
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/FlowDay.Mcp/FlowDay.Mcp.csproj", "src/FlowDay.Mcp/"]
RUN dotnet restore "./src/FlowDay.Mcp/FlowDay.Mcp.csproj"
COPY . .
WORKDIR "/src/src/FlowDay.Mcp"
RUN dotnet build "./FlowDay.Mcp.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FlowDay.Mcp.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FlowDay.Mcp.dll"]
