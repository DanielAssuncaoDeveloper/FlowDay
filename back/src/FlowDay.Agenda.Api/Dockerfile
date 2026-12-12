# Visual Studio Container Tools: https://aka.ms/customizecontainer
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/FlowDay.Agenda.Api/FlowDay.Agenda.Api.csproj", "src/FlowDay.Agenda.Api/"]
RUN dotnet restore "./src/FlowDay.Agenda.Api/FlowDay.Agenda.Api.csproj"
COPY . .
WORKDIR "/src/src/FlowDay.Agenda.Api"
RUN dotnet build "./FlowDay.Agenda.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FlowDay.Agenda.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FlowDay.Agenda.Api.dll"]
