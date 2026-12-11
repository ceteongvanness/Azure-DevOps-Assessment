// App Service Plan + App Service (Linux, .NET 8) for the Campaign Tracker API, with the
// database connection string set as an application setting.
//
// The connection string contains no secret: the app authenticates to Azure SQL with its
// system-assigned managed identity. After the first deployment, grant that identity access:
//   CREATE USER [<appName>] FROM EXTERNAL PROVIDER;
//   ALTER ROLE db_datareader ADD MEMBER [<appName>];
//   ALTER ROLE db_datawriter ADD MEMBER [<appName>];

targetScope = 'resourceGroup'

@description('Base name used for the plan and the web app, e.g. "campaigntracker".')
@minLength(3)
@maxLength(40)
param appName string

@description('Environment suffix, used in resource names.')
@allowed([ 'dev', 'test', 'prod' ])
param environment string = 'dev'

@description('Azure region. Defaults to the resource group location.')
param location string = resourceGroup().location

@description('App Service Plan SKU. B1 is the smallest tier that supports Always On.')
@allowed([ 'B1', 'B2', 'S1', 'P0v3', 'P1v3' ])
param skuName string = 'B1'

@description('Fully qualified Azure SQL server name, e.g. "myserver.database.windows.net".')
param sqlServerFqdn string

@description('Azure SQL database name.')
param sqlDatabaseName string = 'CampaignTracker'

var planName = 'asp-${appName}-${environment}'
var siteName = 'app-${appName}-${environment}'

// Managed identity authentication, so no password appears in config, Bicep or pipeline logs.
var connectionString = 'Server=tcp:${sqlServerFqdn},1433;Database=${sqlDatabaseName};Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'

resource appServicePlan 'Microsoft.Web/serverfarms@2023-12-01' = {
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

resource appService 'Microsoft.Web/sites@2023-12-01' = {
  name: siteName
  location: location
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|8.0'
      alwaysOn: true
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      http20Enabled: true
      healthCheckPath: '/health'
      appSettings: [
        {
          // '__' maps to ':' in .NET configuration, so this is read by
          // builder.Configuration.GetConnectionString("CampaignDb").
          name: 'ConnectionStrings__CampaignDb'
          value: connectionString
        }
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: environment == 'prod' ? 'Production' : 'Staging'
        }
      ]
    }
  }
}

output appServiceName string = appService.name
output appServiceUrl string = 'https://${appService.properties.defaultHostName}'
output appPrincipalId string = appService.identity.principalId
