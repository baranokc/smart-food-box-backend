FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["SmartFoodBox.Api/SmartFoodBox.Api.csproj", "SmartFoodBox.Api/"]
RUN dotnet restore "SmartFoodBox.Api/SmartFoodBox.Api.csproj"
COPY . .
WORKDIR "/src/SmartFoodBox.Api"
RUN dotnet publish "SmartFoodBox.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} dotnet SmartFoodBox.Api.dll"]