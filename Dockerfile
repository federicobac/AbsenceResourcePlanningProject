# React / TypeScript static assets, built with the project's working Bun version.
FROM oven/bun:1.4.5 AS client-build
WORKDIR /src/client
COPY client/package.json client/bun.lock ./
RUN bun install --frozen-lockfile
COPY client/ ./
RUN bun run build && find dist -type f -name '*.map' -delete

# Build the existing .NET 10 API without changing its project references.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api-build
WORKDIR /src
COPY server/ ./server/
RUN dotnet restore server/API/API.csproj
RUN dotnet publish server/API/API.csproj -c Release -o /app/publish --no-restore

# Bun is not needed at runtime: ASP.NET Core serves the static React build.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api-build /app/publish ./
COPY --from=client-build /src/client/dist/ ./wwwroot/
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "API.dll"]
