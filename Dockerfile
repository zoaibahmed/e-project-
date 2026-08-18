# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files and restore dependencies
COPY ["GIVE-AID/GiveAid.csproj", "GIVE-AID/"]
RUN dotnet restore "GIVE-AID/GiveAid.csproj"

# Copy full repository and publish
COPY . .
WORKDIR "/src/GIVE-AID"
RUN dotnet publish "GiveAid.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime Stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Expose port and configure ASP.NET Core URL
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["dotnet", "GiveAid.dll"]
