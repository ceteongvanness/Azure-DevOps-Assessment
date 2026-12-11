// App Service Plan + App Service + 'staging' deployment slot.
// The pipeline deploys to staging, smoke-tests it, then swaps it into production, so releases
// have no downtime and can be rolled back by swapping again.

param siteName string
param planName string
param location string

@description('Deployment slots need Standard (S1) or higher.')
@allowed([ 'S1', 'P0v3', 'P1v3' ])
param skuName string

@description('ASPNETCORE_ENVIRONMENT value for the app.')
param aspnetEnvironment string

param sqlServerFqdn string
param sqlDatabaseName string
param appInsightsSecretUri string

// Managed identity authentication, so the connection string holds no password.
var connectionString = 'Server=tcp:${sqlServerFqdn},1433;Database=${sqlDatabaseName};Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'

var appSettings = [
  {
    // '__' maps to ':' in .NET configuration, so GetConnectionString("CampaignDb") reads this.
    name: 'ConnectionStrings__CampaignDb'
    value: connectionString
  }
  {
    name: 'ASPNETCORE_ENVIRONMENT'
    value: aspnetEnvironment
  }
  {
    // Key Vault reference: App Service resolves it with the app's managed identity.
    name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
    value: '@Microsoft.KeyVault(SecretUri=${appInsightsSecretUri})'
  }
  {
    // Codeless Application Insights auto-instrumentation for .NET on Linux.
    name: 'ApplicationInsightsAgent_EXTENSION_VERSION'
    value: '~3'
  }
]

var siteConfig = {
  linuxFxVersion: 'DOTNETCORE|10.0'
  alwaysOn: true
  minTlsVersion: '1.2'
  ftpsState: 'Disabled'
  http20Enabled: true
  healthCheckPath: '/health'
  appSettings: appSettings
}

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: planName
  location: location
  kind: 'linux'
  sku: {
    name: skuName
  }
  properties: {
    reserved: true // required for Linux plans
  }
}

resource site 'Microsoft.Web/sites@2023-12-01' = {
  name: siteName
  location: location
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: siteConfig
  }
}

resource stagingSlot 'Microsoft.Web/sites/slots@2023-12-01' = {
  parent: site
  name: 'staging'
  location: location
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: siteConfig
  }
}

output siteName string = site.name
output siteHostName string = site.properties.defaultHostName
output stagingHostName string = stagingSlot.properties.defaultHostName
output sitePrincipalId string = site.identity.principalId
output stagingPrincipalId string = stagingSlot.identity.principalId
