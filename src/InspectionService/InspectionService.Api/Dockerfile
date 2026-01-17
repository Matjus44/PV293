FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src
COPY ["src/Shared/Shared.Contracts/Shared.Contracts.csproj", "src/Shared/Shared.Contracts/"]
COPY ["src/InspectionService/InspectionService.Api/InspectionService.Api.csproj", "src/InspectionService/InspectionService.Api/"]
RUN dotnet restore "src/InspectionService/InspectionService.Api/InspectionService.Api.csproj"
COPY . .
WORKDIR "/src/src/InspectionService/InspectionService.Api"
RUN dotnet build "InspectionService.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "InspectionService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "InspectionService.Api.dll"]
