// Campaign Tracker infrastructure.
//
// The brief asks for an App Service Plan, an App Service and a connection-string app setting.
// Those are in modules/appservice.bicep. This file adds what a real environment needs around
// them: Azure SQL with Entra-only auth, Application Insights, Key Vault and a staging slot.
//
// After deployment, the pipeline gives the app identities database access by running
// ../database/grant-app-identity.sql.

targetScope = 'resourceGroup'

@description('Base name, lowercase letters and digits only, e.g. "campaigntracker".')
@minLength(3)
@maxLength(20)
param appName string

@allowed([ 'dev', 'test', 'prod' ])
param environmentName string = 'dev'

param location string = resourceGroup().location

@description('App Service Plan SKU. Deployment slots need S1 or higher.')
@allowed([ 'S1', 'P0v3', 'P1v3' ])
param appServiceSkuName string = 'S1'

@description('Display name of the Entra group that administers Azure SQL. The deploy service principal must be a member.')
param sqlAdminGroupName string

@description('Object ID of that Entra group.')
param sqlAdminGroupObjectId string

param sqlDatabaseName string = 'CampaignTracker'

// Short suffix keeps globally unique names (web app, SQL server, vault) collision-free.
var suffix = take(uniqueString(resourceGroup().id), 6)
var namePrefix = '${appName}-${environmentName}'
var isProd = environmentName == 'prod'

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    namePrefix: namePrefix
    location: location
  }
}

module keyVault 'modules/keyvault.bicep' = {
  name: 'keyvault'
  params: {
    vaultName: 'kv${uniqueString(resourceGroup().id, appName, environmentName)}' // 15 chars, within the 24 limit
    location: location
    appInsightsName: monitoring.outputs.appInsightsName
    enablePurgeProtection: isProd
  }
}

module sql 'modules/sql.bicep' = {
  name: 'sql'
  params: {
    serverName: 'sql-${namePrefix}-${suffix}'
    databaseName: sqlDatabaseName
    location: location
    adminGroupName: sqlAdminGroupName
    adminGroupObjectId: sqlAdminGroupObjectId
  }
}

module appService 'modules/appservice.bicep' = {
  name: 'appservice'
  params: {
    siteName: 'app-${namePrefix}-${suffix}'
    planName: 'asp-${namePrefix}'
    location: location
    skuName: appServiceSkuName
    aspnetEnvironment: isProd ? 'Production' : 'Staging'
    sqlServerFqdn: sql.outputs.serverFqdn
    sqlDatabaseName: sql.outputs.databaseName
    appInsightsSecretUri: keyVault.outputs.appInsightsSecretUri
  }
}

module keyVaultAccess 'modules/keyvault-access.bicep' = {
  name: 'keyvault-access'
  params: {
    vaultName: keyVault.outputs.vaultName
    principalIds: [
      appService.outputs.sitePrincipalId
      appService.outputs.stagingPrincipalId
    ]
  }
}

output appServiceName string = appService.outputs.siteName
output appServiceUrl string = 'https://${appService.outputs.siteHostName}'
output stagingUrl string = 'https://${appService.outputs.stagingHostName}'
output sqlServerName string = sql.outputs.serverName
output sqlServerFqdn string = sql.outputs.serverFqdn
output sqlDatabaseName string = sql.outputs.databaseName
