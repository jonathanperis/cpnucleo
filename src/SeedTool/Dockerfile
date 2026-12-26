# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/aspnet:11.0.1@sha256:7307feb1b08419ff3d001b9f0280fbc090f5ec31f8de3caddac5b460e9e284a9 AS base

LABEL maintainer="Jonathan Peris"

RUN apt-get update && apt-get upgrade -y --no-install-recommends && apt-get install -y --no-install-recommends libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*

USER app
WORKDIR /app

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0.101@sha256:d50f6bd1a60bcc7a16eb0ea542e5663a7ddba5308a35f106c53e5c4465873831 AS build

ARG AOT=false
ARG TRIM=false
ARG EXTRA_OPTIMIZE=false
ARG BUILD_CONFIGURATION=Release
ARG TARGETARCH

WORKDIR /src

COPY ["Directory.Packages.props", "./"]
COPY ["SeedTool/SeedTool.csproj", "SeedTool/"]
COPY ["Infrastructure.Seeding/Infrastructure.Seeding.csproj", "Infrastructure.Seeding/"]
COPY ["Infrastructure/Infrastructure.csproj", "Infrastructure/"]
COPY ["Application/Application.csproj", "Application/"]
COPY ["Domain/Domain.csproj", "Domain/"]

RUN case "${TARGETARCH}" in \
      amd64) rid=linux-x64 ;; \
      arm64) rid=linux-arm64 ;; \
      *) echo "Unsupported TARGETARCH '${TARGETARCH}'" >&2; exit 1 ;; \
    esac \
    && echo "${rid}" > /tmp/rid \
    && dotnet restore "./SeedTool/SeedTool.csproj" -r "${rid}" -p:Configuration=${BUILD_CONFIGURATION} -p:Trim=${TRIM}

COPY . .

RUN dotnet publish "./SeedTool/SeedTool.csproj" --no-restore -r "$(cat /tmp/rid)" -c ${BUILD_CONFIGURATION} -p:Trim=${TRIM} -p:ExtraOptimize=${EXTRA_OPTIMIZE} -o /app/publish

FROM base AS final

ARG ASPNETCORE_ENVIRONMENT=Production

WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=${ASPNETCORE_ENVIRONMENT}

COPY --from=build /app/publish .
ENTRYPOINT ["./SeedTool"]
