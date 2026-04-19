FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["Pegatron.Auth.csproj", "./"]
RUN dotnet restore "Pegatron.Auth.csproj"

COPY . .
RUN dotnet publish "Pegatron.Auth.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "Pegatron.Auth.dll"]
