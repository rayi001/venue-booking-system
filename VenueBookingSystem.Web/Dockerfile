# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["VenueBookingSystem.Web/VenueBookingSystem.Web.csproj", "VenueBookingSystem.Web/"]
COPY ["VenueBookingSystem.Application/VenueBookingSystem.Application.csproj", "VenueBookingSystem.Application/"]
COPY ["VenueBookingSystem.Domain/VenueBookingSystem.Domain.csproj", "VenueBookingSystem.Domain/"]

RUN dotnet restore "VenueBookingSystem.Web/VenueBookingSystem.Web.csproj"

COPY . .
WORKDIR /src/VenueBookingSystem.Web
RUN dotnet publish "VenueBookingSystem.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "VenueBookingSystem.Web.dll"]
