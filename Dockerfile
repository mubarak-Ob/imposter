# syntax=docker/dockerfile:1

## ---- Build stage: SDK image, restore, test, build Tailwind CSS, publish ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /src

# Restore first, from just the project files, so this layer is cached across
# source-only changes.
COPY WordImposter.slnx ./
COPY src/WordImposter.Web/WordImposter.Web.csproj src/WordImposter.Web/
COPY tests/WordImposter.Tests/WordImposter.Tests.csproj tests/WordImposter.Tests/
RUN dotnet restore WordImposter.slnx

COPY . .

# Download the standalone Tailwind CSS CLI (no Node/npm) for the image's target
# architecture, matching the version already pinned for local dev. Checksums below
# are the published sha256sums for tailwindcss v4.3.3 linux-x64 / linux-arm64.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl ca-certificates \
    && rm -rf /var/lib/apt/lists/*
RUN set -eux; \
    case "$TARGETARCH" in \
      amd64) TW_ASSET=tailwindcss-linux-x64; TW_SHA256=dc61b3ac6b8c9ca874c0cc4c57b2409791a64c5540404ca5f5367360babc313a ;; \
      arm64) TW_ASSET=tailwindcss-linux-arm64; TW_SHA256=55fd0b241214eff3de1e8ee4f22796662f2d2e7a49bcfca7477cfd0bac398195 ;; \
      *) echo "unsupported TARGETARCH: $TARGETARCH" >&2; exit 1 ;; \
    esac; \
    mkdir -p src/WordImposter.Web/.bin; \
    curl -sSL -o src/WordImposter.Web/.bin/tailwindcss \
      "https://github.com/tailwindlabs/tailwindcss/releases/download/v4.3.3/${TW_ASSET}"; \
    echo "${TW_SHA256}  src/WordImposter.Web/.bin/tailwindcss" | sha256sum -c -; \
    chmod +x src/WordImposter.Web/.bin/tailwindcss

# Fail the image build if any test fails.
RUN dotnet test tests/WordImposter.Tests/WordImposter.Tests.csproj -c Release --no-restore

# Publishing triggers the BuildTailwindCss MSBuild target (src/WordImposter.Web/WordImposter.Web.csproj),
# which now finds .bin/tailwindcss and regenerates wwwroot/css/site.css before publish completes.
RUN dotnet publish src/WordImposter.Web/WordImposter.Web.csproj -c Release --no-restore -o /app/publish

## ---- Runtime stage: ASP.NET runtime only, no SDK ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "WordImposter.Web.dll"]
