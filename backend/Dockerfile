FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY SeniorLab.sln ./
COPY src/SeniorLab.Domain/SeniorLab.Domain.csproj src/SeniorLab.Domain/
COPY src/SeniorLab.Application/SeniorLab.Application.csproj src/SeniorLab.Application/
COPY src/SeniorLab.Infrastructure/SeniorLab.Infrastructure.csproj src/SeniorLab.Infrastructure/
COPY src/SeniorLab.Api/SeniorLab.Api.csproj src/SeniorLab.Api/
COPY tests/SeniorLab.Tests/SeniorLab.Tests.csproj tests/SeniorLab.Tests/

RUN dotnet restore SeniorLab.sln

COPY . .
RUN dotnet test tests/SeniorLab.Tests/SeniorLab.Tests.csproj -c Release --no-restore
RUN dotnet publish src/SeniorLab.Api/SeniorLab.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
USER app

COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
  CMD curl -fsS http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "SeniorLab.Api.dll"]
