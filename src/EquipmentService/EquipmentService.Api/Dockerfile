FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src
COPY ["src/Shared/Shared.Contracts/Shared.Contracts.csproj", "src/Shared/Shared.Contracts/"]
COPY ["src/EquipmentService/EquipmentService.Api/EquipmentService.Api.csproj", "src/EquipmentService/EquipmentService.Api/"]
RUN dotnet restore "src/EquipmentService/EquipmentService.Api/EquipmentService.Api.csproj"
COPY . .
WORKDIR "/src/src/EquipmentService/EquipmentService.Api"
RUN dotnet build "EquipmentService.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "EquipmentService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "EquipmentService.Api.dll"]
