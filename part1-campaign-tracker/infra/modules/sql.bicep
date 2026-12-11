// Azure SQL with Microsoft Entra-only authentication: SQL logins and passwords are disabled.
// The Entra admin is a group. Put the deployment service principal (for migrations) and the
// DBAs in it, instead of naming individuals.

param serverName string
param databaseName string
param location string

@description('Display name of the Entra group that administers the server.')
param adminGroupName string

@description('Object ID of that Entra group.')
param adminGroupObjectId string

@description('Database SKU. Basic is enough for dev; use a vCore or serverless SKU for prod.')
param databaseSkuName string = 'Basic'

resource sqlServer 'Microsoft.Sql/servers@2021-11-01' = {
  name: serverName
  location: location
  properties: {
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      principalType: 'Group'
      login: adminGroupName
      sid: adminGroupObjectId
      tenantId: subscription().tenantId
      azureADOnlyAuthentication: true
    }
  }
}

// Lets Azure-hosted services (the App Service) reach the server. In production this would be a
// private endpoint with public access disabled. That needs VNet integration and is out of scope here.
resource allowAzureServices 'Microsoft.Sql/servers/firewallRules@2021-11-01' = {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource database 'Microsoft.Sql/servers/databases@2021-11-01' = {
  parent: sqlServer
  name: databaseName
  location: location
  sku: {
    name: databaseSkuName
  }
}

output serverName string = sqlServer.name
output serverFqdn string = sqlServer.properties.fullyQualifiedDomainName
output databaseName string = database.name
