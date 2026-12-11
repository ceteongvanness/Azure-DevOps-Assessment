using './main.bicep'

param appName = 'campaigntracker'
param environmentName = 'dev'
param appServiceSkuName = 'S1'
param sqlDatabaseName = 'CampaignTracker'

// Read from environment variables that the deploy workflow sets from GitHub environment
// variables (see docs/deployment.md). Not secrets, but environment-specific.
param sqlAdminGroupName = readEnvironmentVariable('SQL_ADMIN_GROUP_NAME', '')
param sqlAdminGroupObjectId = readEnvironmentVariable('SQL_ADMIN_GROUP_OBJECT_ID', '')
