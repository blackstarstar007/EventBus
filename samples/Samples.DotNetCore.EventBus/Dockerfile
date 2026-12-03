FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
ENV TZ=Asia/Shanghai
ENV ASPNETCORE_HTTP_PORTS=80
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /
COPY ["nuget.config", "."]
COPY ["samples/Samples.DotNetCore.EventBus/Samples.DotNetCore.EventBus.csproj", "samples/Samples.DotNetCore.EventBus/"]
COPY ["src/DotNetCore.EventBus/DotNetCore.EventBus.csproj", "src/DotNetCore.EventBus/"]
COPY ["src/DotNetCore.EventBus.Infrastructure/DotNetCore.EventBus.Infrastructure.csproj", "src/DotNetCore.EventBus.Infrastructure/"]
COPY ["src/DotNetCore.EventBus.Default/DotNetCore.EventBus.Default.csproj", "src/DotNetCore.EventBus.Default/"]
COPY ["src/DotNetCore.EventBus.Redis/DotNetCore.EventBus.Redis.csproj", "src/DotNetCore.EventBus.Redis/"]
COPY ["src/DotNetCore.EventBus.Kafka/DotNetCore.EventBus.Kafka.csproj", "src/DotNetCore.EventBus.Kafka/"]

RUN dotnet restore "samples/Samples.DotNetCore.EventBus/Samples.DotNetCore.EventBus.csproj"
COPY . .
WORKDIR "/samples/Samples.DotNetCore.EventBus"
RUN dotnet build "Samples.DotNetCore.EventBus.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Samples.DotNetCore.EventBus.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Samples.DotNetCore.EventBus.dll"]