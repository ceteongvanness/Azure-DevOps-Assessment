// Grants identities read access to secrets in the vault (and nothing else).
// This is a separate module because the app identities only exist after the site is created,
// and the site needs the vault's secret URI first.

param vaultName string

@description('Principal IDs (managed identities) that may read secrets.')
param principalIds array

// Built-in role: Key Vault Secrets User
var secretsUserRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')

resource vault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: vaultName
}

resource secretReaders 'Microsoft.Authorization/roleAssignments@2022-04-01' = [for principalId in principalIds: {
  name: guid(vault.id, principalId, secretsUserRoleId)
  scope: vault
  properties: {
    roleDefinitionId: secretsUserRoleId
    principalId: principalId
    principalType: 'ServicePrincipal'
  }
}]
