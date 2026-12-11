// Key Vault with RBAC authorisation. It holds the Application Insights connection string, which the
// web app reads through a Key Vault reference. The same pattern covers any secret added later
// (third-party API keys and so on), so no secret ever lives in app settings or the pipeline.

param vaultName string
param location string
param appInsightsName string

@description('Purge protection cannot be turned off once enabled, so it is on for prod only.')
param enablePurgeProtection bool = false

resource appInsights 'Microsoft.Insights/components@2020-02-02' existing = {
  name: appInsightsName
}

resource vault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: vaultName
  location: location
  properties: {
    tenantId: subscription().tenantId
    sku: { family: 'A', name: 'standard' }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 30
    enablePurgeProtection: enablePurgeProtection ? true : null
  }
}

resource appInsightsSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: vault
  name: 'AppInsightsConnectionString'
  properties: {
    value: appInsights.properties.ConnectionString
  }
}

output vaultName string = vault.name
// Versionless URI, so the app picks up a rotated value automatically.
output appInsightsSecretUri string = appInsightsSecret.properties.secretUri
