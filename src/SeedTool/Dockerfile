# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/aspnet:11.0.1@sha256:5cc5fe85eb117efd296c76547c44d24ff2aea1e90000a881f0a1c15748efda60 AS base

LABEL maintainer="Jonathan Peris"

RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*

USER app
WORKDIR /app

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0.101@sha256:2a660309f71c98a08ed4f643fa97af262918c1ceb692121c05b08ad9b5e36e01 AS build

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
