# One image holding the API and the Angular SPA (served from wwwroot), the same layout that
# the deploy pipeline zips for App Service. Build context: part1-campaign-tracker/

# --- Angular ---
FROM node:22-alpine AS web
WORKDIR /src
COPY frontend/campaign-tracker-web/package.json frontend/campaign-tracker-web/package-lock.json ./
RUN npm ci
COPY frontend/campaign-tracker-web/ ./
RUN npm run build

# --- API ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY backend/CampaignTracker.Api/CampaignTracker.Api.csproj CampaignTracker.Api/
RUN dotnet restore CampaignTracker.Api/CampaignTracker.Api.csproj
COPY backend/CampaignTracker.Api/ CampaignTracker.Api/
RUN dotnet publish CampaignTracker.Api/CampaignTracker.Api.csproj -c Release -o /app --no-restore

# --- Runtime ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /src/dist/campaign-tracker-web/browser ./wwwroot
# The .NET 10 images include a non-root 'app' user and listen on 8080 by default.
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "CampaignTracker.Api.dll"]
