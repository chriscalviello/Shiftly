# Azure App Service deployment

Shiftly is deployed as a single ASP.NET Core application. The GitHub Actions workflow builds the React frontend, copies its production assets into the API's `wwwroot`, publishes the .NET 8 API, and deploys the combined output to Azure App Service.

## Database: Azure SQL Database

The application uses SQL Server through the EF Core SQL Server provider. The production database should be an Azure SQL Database; the SQL logical server can host separate databases for other applications.

The API reads its connection string from the `DB_CONNECTION_STRING` App Service application setting. Do not commit connection strings, SQL passwords or other credentials to the repository.

In App Service, open **Settings > Environment variables** (or **Configuration > Application settings** in the older portal experience), add `DB_CONNECTION_STRING`, and set it to the connection string for the `shiftly-db` database. Save and restart the App Service.

Use the database-specific connection string, not the logical server's master database. For initial setup, SQL authentication can be used with a dedicated database user; do not use the server administrator account for the application. Managed identity can be configured later to remove SQL passwords from application settings.

The SQL logical server firewall must allow connections from the App Service. For initial setup, you can allow Azure services/resources to access the server or add the App Service's outbound IP addresses. Prefer a more restrictive network configuration when practical.

The application applies EF Core migrations at startup. The first deployment to a newly created empty database creates the schema automatically. Back up the database before deploying schema changes after real data has been added.

## Azure App Service configuration

- **Operating System:** Linux
- **Plan:** F1 is suitable for a lightweight demo / evaluation only.
- **Application setting:** `ASPNETCORE_ENVIRONMENT=Production`
- **Application setting:** `DB_CONNECTION_STRING` (Azure SQL connection string)

The F1 plan is heavily constrained and has no SLA. It is not intended for production workloads. Expect cold starts, throttling or temporary unavailability under load.

## GitHub Actions

The workflow is `.github/workflows/main_shiftly-demo.yml`.

It deploys on pushes to `main` and can also be started manually from the Actions tab. The Azure-generated OpenID Connect secrets are referenced by the workflow:

- `AZUREAPPSERVICE_CLIENTID_B7CE3C7AA5F040E5BFC69E9648E154B6`
- `AZUREAPPSERVICE_TENANTID_26A23E6D58E3402A8C250856C7833DC3`
- `AZUREAPPSERVICE_SUBSCRIPTIONID_C46A6E8BA1054E3CBC6D02C4196FB948`

Make sure these repository secrets exist and that the federated credential in Azure trusts this repository and the `main` branch (or the GitHub Environment/subject configured in Azure).

## URLs

- Frontend: `https://<app-name>.azurewebsites.net/`
- API: `https://<app-name>.azurewebsites.net/api/...`
- Swagger: `https://<app-name>.azurewebsites.net/swagger`

The frontend uses same-origin API requests, so no production CORS origin or frontend API URL is required.

## First deployment checklist

1. Create the Azure SQL database named `shiftly-db`.
2. Configure its firewall/networking to allow the App Service to connect.
3. Add `DB_CONNECTION_STRING` to App Service environment variables. Use the `shiftly-db` catalog and a dedicated application login.
4. Confirm the three GitHub Actions secrets and Azure federated credential are configured.
5. Merge the database migration branch into `main`, or manually run the workflow against the branch for a first test.
6. After deployment, open the site and verify that the database schema was created and the registration flow works.
7. Restart the App Service and verify the database and login still work.

## Current MVP limitations

- F1 has very limited compute and storage and may sleep when idle.
- The Azure SQL free offer has monthly compute and storage limits; configure its free-limit behavior to pause rather than incur overage charges.
- No custom domain, staging slot, autoscaling or production availability guarantee is included.
