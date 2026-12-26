FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY WorkflowSlaEngine.sln ./
COPY src/WorkflowSlaEngine.Domain/WorkflowSlaEngine.Domain.csproj src/WorkflowSlaEngine.Domain/
COPY src/WorkflowSlaEngine.Application/WorkflowSlaEngine.Application.csproj src/WorkflowSlaEngine.Application/
COPY src/WorkflowSlaEngine.Infrastructure/WorkflowSlaEngine.Infrastructure.csproj src/WorkflowSlaEngine.Infrastructure/
COPY src/WorkflowSlaEngine.Api/WorkflowSlaEngine.Api.csproj src/WorkflowSlaEngine.Api/
COPY tests/WorkflowSlaEngine.Tests/WorkflowSlaEngine.Tests.csproj tests/WorkflowSlaEngine.Tests/
RUN dotnet restore src/WorkflowSlaEngine.Api/WorkflowSlaEngine.Api.csproj

COPY . .
RUN dotnet publish src/WorkflowSlaEngine.Api/WorkflowSlaEngine.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=5s --retries=12 CMD curl -fsS http://127.0.0.1:8080/api/health || exit 1
ENTRYPOINT ["dotnet", "WorkflowSlaEngine.Api.dll"]
