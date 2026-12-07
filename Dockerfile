FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ProofStack.sln Directory.Build.props global.json ./
COPY src/ProofStack.Domain/ProofStack.Domain.csproj src/ProofStack.Domain/
COPY src/ProofStack.Application/ProofStack.Application.csproj src/ProofStack.Application/
COPY src/ProofStack.AI/ProofStack.AI.csproj src/ProofStack.AI/
COPY src/ProofStack.Infrastructure/ProofStack.Infrastructure.csproj src/ProofStack.Infrastructure/
COPY src/ProofStack.AssessmentWorker/ProofStack.AssessmentWorker.csproj src/ProofStack.AssessmentWorker/
COPY src/ProofStack.Web/ProofStack.Web.csproj src/ProofStack.Web/
COPY tests/ProofStack.Domain.Tests/ProofStack.Domain.Tests.csproj tests/ProofStack.Domain.Tests/
COPY tests/ProofStack.Application.Tests/ProofStack.Application.Tests.csproj tests/ProofStack.Application.Tests/
COPY tests/ProofStack.AI.Tests/ProofStack.AI.Tests.csproj tests/ProofStack.AI.Tests/
COPY tests/ProofStack.Integration.Tests/ProofStack.Integration.Tests.csproj tests/ProofStack.Integration.Tests/

RUN dotnet restore src/ProofStack.Web/ProofStack.Web.csproj

COPY . .
RUN dotnet publish src/ProofStack.Web/ProofStack.Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
# Passport and interview PDFs need a font file (see PdfFontResolver).
RUN apt-get update \
    && apt-get install -y --no-install-recommends fonts-liberation \
    && rm -rf /var/lib/apt/lists/*
USER $APP_UID
ENTRYPOINT ["dotnet", "ProofStack.Web.dll"]
