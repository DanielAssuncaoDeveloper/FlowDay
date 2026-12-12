# Visual Studio Container Tools: https://aka.ms/customizecontainer
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/FlowDay.Agent/FlowDay.Agent.csproj", "src/FlowDay.Agent/"]
RUN dotnet restore "./src/FlowDay.Agent/FlowDay.Agent.csproj"
COPY . .
WORKDIR "/src/src/FlowDay.Agent"
RUN dotnet build "./FlowDay.Agent.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FlowDay.Agent.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FlowDay.Agent.dll"]
