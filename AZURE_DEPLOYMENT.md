# Azure App Service deployment

Shiftly is deployed as a single ASP.NET Core application. The GitHub Actions workflow builds the React frontend, copies its production assets into the API's `wwwroot`, publishes the .NET 8 API, and deploys the combined output to Azure App Service.

## Important: SQLite and the App Service operating system

The current MVP uses SQLite. **Use a Windows App Service (F1) for this setup. Do not select Linux while the application uses SQLite.** Microsoft's Linux App Service documentation explicitly warns that its network-mounted file system prevents the exclusive file locking SQLite requires.

If you later want to use Linux App Service, migrate the database to a server database such as Azure SQL or PostgreSQL first.

The API stores its default production SQLite database under `%HOME%/data/shiftly.db` (or the equivalent `HOME/data` path). App Service's home directory is the persistent location; do not change this to the deployment directory.

## Azure App Service configuration

In the App Service, configure:

- **Operating System:** Windows
- **Stack:** .NET 8 (if selecting a built-in stack)
- **Plan:** F1 is suitable for a lightweight demo / evaluation only.
- **Application setting:** `ASPNETCORE_ENVIRONMENT=Production`

The application automatically applies EF Core migrations at startup. Keep a backup before deploying schema changes once the database contains data.

The F1 plan is heavily constrained (shared compute, 60 CPU minutes per day and 1 GB storage) and has no SLA. It is not intended for production workloads. Expect cold starts, throttling or temporary unavailability under load.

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

The frontend uses same-origin API requests, so no production CORS origin or frontend API URL is required. Swagger remains enabled only in Development.

## First deployment checklist

1. Create/configure the App Service as **Windows + F1**.
2. Add `ASPNETCORE_ENVIRONMENT=Production` under Configuration > Application settings.
3. Confirm the three GitHub Actions secrets and Azure federated credential are configured.
4. Merge the deployment branch into `main`, or manually run the workflow against the deployment branch for a first test.
5. After deployment, open the site, register against an existing organization identifier, sign in, and verify departments, team and schedule pages.
6. Restart the App Service and verify that the database and login still work.

## Current MVP limitations

- SQLite is intended for a single-instance demo, not concurrent production traffic or horizontal scaling.
- F1 has very limited compute and storage and may sleep when idle.
- No custom domain, staging slot, autoscaling or production availability guarantee is included.
- Use a managed database and a paid App Service tier before treating this as a production service.
