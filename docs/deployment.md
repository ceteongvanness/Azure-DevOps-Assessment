# Deployment: one-time Azure and GitHub setup

The [Deploy workflow](../.github/workflows/deploy.yml) signs in to Azure with **OpenID Connect**. GitHub issues a short-lived token for each run, and Azure trusts it through a federated credential. No client secret, certificate or publish profile is stored in the repository or in GitHub secrets.

## What the pipeline does

```
push to main
  └─ CI (unit tests, Testcontainers integration tests, Angular tests/build, Bicep lint)
      └─ package: Angular + API → one zip, EF Core migration bundle
          └─ deploy-dev (GitHub environment "dev")
              1. az deployment group what-if      preview infra changes in the log
              2. az deployment group create       App Service + staging slot, SQL, Key Vault, App Insights
              3. temp SQL firewall rule           for this runner only, always removed afterwards
              4. efbundle                         apply EF Core migrations
              5. grant-app-identity.sql           app + slot identities get db_datareader/db_datawriter
              6. deploy zip → staging slot
              7. smoke test staging               /health and /api/campaigns/1
              8. swap staging → production        no downtime; swap back to roll back
              9. verify production /health
```

If the staging smoke test fails, the swap never happens, so production keeps serving the previous version.

## One-time setup (about 10 minutes, Azure CLI)

```bash
SUB=<subscription-id>
RG=rg-campaigntracker-dev
LOCATION=southeastasia
REPO=<github-owner>/<repo-name>

az account set -s $SUB
az group create -n $RG -l $LOCATION

# 1. App registration + service principal for GitHub Actions
APP_ID=$(az ad app create --display-name gh-campaigntracker-deploy --query appId -o tsv)
SP_ID=$(az ad sp create --id $APP_ID --query id -o tsv)

# 2. Trust tokens from the "dev" environment of this repo only
az ad app federated-credential create --id $APP_ID --parameters "{
  \"name\": \"github-dev\",
  \"issuer\": \"https://token.actions.githubusercontent.com\",
  \"subject\": \"repo:$REPO:environment:dev\",
  \"audiences\": [\"api://AzureADTokenExchange\"]
}"

# 3. Azure RBAC on the resource group only:
#    Contributor to deploy resources; RBAC Administrator to create the Key Vault role assignments.
az role assignment create --assignee-object-id $SP_ID --assignee-principal-type ServicePrincipal \
  --role Contributor --scope /subscriptions/$SUB/resourceGroups/$RG
az role assignment create --assignee-object-id $SP_ID --assignee-principal-type ServicePrincipal \
  --role "Role Based Access Control Administrator" --scope /subscriptions/$SUB/resourceGroups/$RG

# 4. Entra group that administers Azure SQL. The pipeline needs to be in it to run migrations
#    and create the app's database users. Add yourself too for ad-hoc access.
GROUP_ID=$(az ad group create --display-name sql-campaigntracker-admins \
  --mail-nickname sql-campaigntracker-admins --query id -o tsv)
az ad group member add --group $GROUP_ID --member-id $SP_ID
```

> To create users `FROM EXTERNAL PROVIDER`, the SQL server's own identity needs Microsoft Graph read permissions. In many tenants this is already allowed. If `grant-app-identity.sql` fails with a Graph permission error, assign the server's managed identity the **Directory Readers** role, or ask your tenant admin.

## GitHub configuration

In the repository, go to **Settings → Environments → New environment → `dev`** and add these **variables**. They're identifiers, not secrets:

| Variable | Value |
|---|---|
| `AZURE_CLIENT_ID` | `$APP_ID` |
| `AZURE_TENANT_ID` | `az account show --query tenantId -o tsv` |
| `AZURE_SUBSCRIPTION_ID` | `$SUB` |
| `AZURE_RESOURCE_GROUP` | `$RG` |
| `SQL_ADMIN_GROUP_NAME` | `sql-campaigntracker-admins` |
| `SQL_ADMIN_GROUP_OBJECT_ID` | `$GROUP_ID` |

Optional: add **required reviewers** on the environment to get a manual approval gate before deployment. For a `prod` environment, copy the `deploy-dev` job, point it at `environment: prod` and a `main.prod.bicepparam`, and add a separate federated credential with subject `repo:$REPO:environment:prod`.

## Cost and clean-up

S1 App Service and Basic SQL cost roughly USD 75 a month. Delete everything when you're done:

```bash
az group delete -n $RG --yes --no-wait
```
