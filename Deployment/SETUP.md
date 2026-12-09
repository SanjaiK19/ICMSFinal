# ClaimSphere setup and deployment guide

## 1. What changed

- `InsuranceClaimManagement/ApiClients`: typed implementations of all six service interfaces. The original MVC CRUD actions remain intact and now call API endpoints via DI. URL encoding preserves RowVersion and report filters; 204 maps to success, API ProblemDetails maps to existing ServiceResult. Multipart uploads and protected downloads travel through the API. Report CSV is formatted in MVC from API-provided report data.
- `AccountController` and `ApiCookieEvents`: login calls the API; encrypted/signed Secure HttpOnly SameSite=Lax MVC cookie stores the access token (not browser JavaScript/localStorage). API `/api/auth/me` rechecks current roles on authenticated MVC requests. Cookie expiry follows token expiry; no silent refresh. No CORS is needed for these server-to-server calls. Existing antiforgery attributes remain intact.
- `LoginApiController`, `JwtAuthenticationExtensions`: API Identity validates credentials/lockout, issues 30-minute HS256 tokens from a configuration-only 256-bit+ key, validates issuer/audience/expiry/algorithm/signature, and reloads active account, lockout, email confirmation, security stamp and roles on each authorized request. User `uid`/stamp come only from API-issued tokens, not request-provided user/role headers. Login is rate-limited per observed IP in memory (all requests relayed by MVC may share an IP). Production Swagger is disabled. Existing accounts with 2FA enabled are rejected (2FA flow is not implemented). Admin-provisioned accounts are treated as email-confirmed as in the original source.
- API no longer references MVC; old development-only JWT extension moved/replaced. MVC no longer configures a database or seeds roles. API seeding is opt-in except in local Development. Existing database migration files are preserved; no new schema change is intended. New design-time EF factory uses `ConnectionStrings__DefaultConnection` environment variable.
- Private Azure Blob storage with managed identity via `DefaultAzureCredential` (or secure connection-string override for testing), unique names, no overwrites, no public URLs. Development may use existing local storage. Fixed existing corrected-document upload issue and nested reviewer navigation.
- `Processing:Mode=Azure`: API saves a request snapshot `requests/{submissionId:N}.json`, associates evidence and sets claim/submission Processing/Pending. Function validates immutable JSON and actual SQL master data, checks evidence existence, updates statuses/history in a serializable transaction and returns outcome. Repeat invocations do not apply a second database update. Existing ReviewService rechecks and deducts coverage only during administrator approval; Function does not pay or reserve money.
- `logicapp.workflow.definition.json` is a **template**, not a deployed workflow. It receives Event Grid events, validates webhook subscription, acknowledges delivery, filters request JSON, invokes Function with retry, then sends a generic email via Office 365 after persistence. Actual connector, parameters, event subscription and permissions must be configured.

## 2. Run locally (PowerShell 7, Windows)

Use the SDK matching the ZIP: .NET 9 for assignment-only training; .NET 10 for the LTS deployment candidate. For .NET 10 use a supported IDE or CLI. Start from the extracted solution folder. Install SQL Server / LocalDB and ensure the chosen database is reachable. Use a disposable test DB first. These commands are examples; replace values locally, never commit secrets.

```powershell
$api = 'InsuranceClaimManagementSystem.API/InsuranceClaimManagement.API.csproj'
$core = 'InsuranceClaimManagementSystem.Core/InsuranceClaimManagement.Core.csproj'
$mvc = 'InsuranceClaimManagement/InsuranceClaimManagement.csproj'
$function = 'InsuranceClaimManagementSystem.Functions/InsuranceClaimManagement.Functions.csproj'
$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=ClaimSphereTest;Trusted_Connection=True;TrustServerCertificate=True;'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
# Generate a random signing key once and store in API user-secrets; never print or commit it.
$key = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet user-secrets set 'Jwt:SigningKey' $key --project $api
Remove-Variable key
dotnet user-secrets set 'BootstrapAdmin:Email' 'admin@claimsphere.example' --project $api
# Choose a strong unique password when prompted; stored outside repo (user-secrets are not encrypted at rest).
$pw = Read-Host 'Bootstrap admin password' -MaskInput
dotnet user-secrets set 'BootstrapAdmin:Password' $pw --project $api
Remove-Variable pw
# Optional: provision demo holder/reviewer via API secrets; otherwise use admin user-management UI.
# dotnet user-secrets set 'DevelopmentUsers:PolicyholderPassword' YOUR_LOCAL_PASSWORD --project $api
# dotnet user-secrets set 'DevelopmentUsers:ReviewerPassword' YOUR_LOCAL_PASSWORD --project $api
dotnet dev-certs https --trust
dotnet restore InsuranceClaimManagement.sln
dotnet build InsuranceClaimManagement.sln -c Release
# Install/update dotnet-ef tool at the same major version as the EF packages in your ZIP.
# dotnet tool install --global dotnet-ef --version 9.0.23    # training only
# dotnet tool install --global dotnet-ef --version 10.0.15   # LTS version
# If already installed use dotnet tool update with the relevant version.
dotnet ef migrations list --project $core --startup-project $api
dotnet ef migrations script --idempotent --project $core --startup-project $api -o migrate.sql
dotnet ef database update --project $core --startup-project $api
# After migration, run API:
dotnet run --project $api --launch-profile https
```

In a separate terminal, from the same folder:

```powershell
dotnet run --project InsuranceClaimManagement/InsuranceClaimManagement.csproj --launch-profile https
```

- MVC: https://localhost:7188 ; API: https://localhost:7115 ; Swagger: https://localhost:7115/swagger
- The API process needs the connection-string environment variable above (or place it in API user-secrets for runtime and set environment variable for EF commands). MVC does not need SQL credentials. `ApiSettings:BaseUrl` is preconfigured in MVC Development appsettings. Do not launch HTTP-only profiles.
- Login as bootstrap admin. Create a Policyholder and Reviewer; create policy type and policy; sign in as the policyholder to submit a draft with evidence. In local processing mode, it moves directly to PendingReview after synchronous validation. Approve after reviewer recommendation; check coverage reduction.
- Existing DB: take a backup and inspect `__EFMigrationsHistory`; do not blindly apply migrations to a database previously created from `Documentation/InsuranceClaimDB.sql`. Original migrations may need a baseline/reconciliation; .NET 10 EF model changes must be reviewed with `dotnet ef migrations has-pending-model-changes`. Generate and review a new migration only if required. Do not delete migration history or suppress model validation.

## 3. Azure resources

Recommended separate application deployment (your selected architecture): one Resource Group, one compatible App Service Plan and two Web Apps (`claimsphere-mvc` and `claimsphere-api`, unique names), one Azure SQL database, one Storage Account with private `claims` container and private dead-letter container, one Event Grid subscription, one Logic App Consumption and Office 365 API connection, one Function App (Functions v4, isolated .NET 10 for production) with required host storage. Both Web Apps can share an App Service Plan if region, OS, plan and SKU are compatible. Function hosting is separate from that plan unless deliberately using an eligible dedicated plan. Configure budget and cleanup test resources.

The assignment says one Web App; two Web Apps are an architectural deviation, not a requirement of ASP.NET Core. Confirm with trainer. .NET 9 is out of support; don't deploy it as a real production service.

### 3a. Database and managed identity

Create Azure SQL database. Apply reviewed idempotent migrations via a privileged deployment identity; runtime identities must not be schema owners. Enable system-assigned managed identities on API and Function; set Microsoft Entra administrator on SQL server and create corresponding contained database users. Example in target database as authorized administrator (substitute exact identity names):

```sql
CREATE USER [YOUR-API-APP] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [YOUR-API-APP];
ALTER ROLE db_datawriter ADD MEMBER [YOUR-API-APP];
CREATE USER [YOUR-FUNCTION-APP] FROM EXTERNAL PROVIDER;
GRANT SELECT ON dbo.ClaimSubmissions TO [YOUR-FUNCTION-APP];
GRANT UPDATE ON dbo.ClaimSubmissions TO [YOUR-FUNCTION-APP];
GRANT SELECT, UPDATE ON dbo.Claims TO [YOUR-FUNCTION-APP];
GRANT SELECT ON dbo.Policies TO [YOUR-FUNCTION-APP];
GRANT SELECT ON dbo.ClaimDocuments TO [YOUR-FUNCTION-APP];
GRANT SELECT ON dbo.AspNetUsers TO [YOUR-FUNCTION-APP];
GRANT INSERT ON dbo.ClaimStatusHistories TO [YOUR-FUNCTION-APP];
```

Review EF-generated table names and required SQL permissions (e.g. OUTPUT/rowversion access). Verify network access from API and Function; prefer private endpoints/VNet integration where available; avoid broadly enabling SQL access for every Azure service. Connection example: `Server=tcp:YOUR-SERVER.database.windows.net,1433;Initial Catalog=YOUR-DB;Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;`.

### 3b. Blob Storage

Disable account-level anonymous public blob access and create `claims` with Private access. Grant API managed identity `Storage Blob Data Contributor` scoped to that container; grant Function `Storage Blob Data Reader`. Allow network access only as needed. Configure Function host storage separately (identity-based connection if supported, or secure configuration). Existing local-development evidence is not automatically migrated; copy files with original blob names if carrying over a DB. Never use public evidence URLs or SAS in browser responses.

### 3c. App settings

Use Azure Environment variables (double underscores); prefer Azure Key Vault references for secrets. Configure HTTPS Only on all apps. Configure supported .NET stack, production environment, deployment identities, access restrictions and persistent ASP.NET Core data-protection keys (App Service default persistent key ring for same slot; verify for multi-instance or slot swaps). Keep signing keys out of MVC and Function.

| Setting | MVC | API | Function |
| --- | --- | --- | --- |
| ASPNETCORE_ENVIRONMENT | Production | Production | n/a |
| ApiSettings__BaseUrl | `https://YOUR-API-HOST/` | — | — |
| ConnectionStrings__DefaultConnection | — | Azure SQL managed identity | Azure SQL managed identity |
| Jwt__Issuer | — | ClaimSphere | — |
| Jwt__Audience | — | claimsphere-api | — |
| Jwt__SigningKey | — | unique random base64 32+ bytes, Key Vault reference | — |
| Storage__Provider | — | AzureBlob | AzureBlob |
| Storage__ServiceUri | — | `https://YOUR-STORAGE.blob.core.windows.net/` | same |
| Storage__Container | — | claims | claims |
| Processing__Mode | — | Azure | — |
| BootstrapAdmin__SeedOnStartup | — | true for first bootstrap only, then false | — |
| BootstrapAdmin__Email / Password | — | initial admin via secure settings, then remove | — |
| FUNCTIONS_WORKER_RUNTIME | — | — | dotnet-isolated |
| AzureWebJobsStorage | — | — | host storage configuration (secure) |

Bootstrap roles/admin after migration with API on one instance, then turn off startup seeding and remove bootstrap credentials. No production test accounts by default. Rotate JWT key by replacing key and restarting API (all existing sessions invalidated). No refresh tokens; sign in again every 30 minutes. Logout clears MVC cookie; a copied access token remains usable until expiry unless security stamp is rotated/disabled. Use Entra ID/OIDC, MFA, centralized distributed throttling and session/token revocation strategy for real production. The self-issued JWT scheme is scoped to this training application; it is not an enterprise identity provider.

### 3d. Publish separately

```powershell
dotnet publish InsuranceClaimManagementSystem.API/InsuranceClaimManagement.API.csproj -c Release -o publish/api
dotnet publish InsuranceClaimManagement/InsuranceClaimManagement.csproj -c Release -o publish/mvc
dotnet publish InsuranceClaimManagementSystem.Functions/InsuranceClaimManagement.Functions.csproj -c Release -o publish/function
```

Publish contents of `publish/api` to API Web App, `publish/mvc` to MVC Web App and `publish/function` to Function App (Visual Studio Publish, ZIP deployment, or GitHub Actions with configured OIDC). Core DLL included in all outputs; no Core Web App. Verify API URL and 401 on anonymous `/api/auth/me`. Keep production API Swagger disabled. A real production release should use staged environments, CI build/restore/audit/tests, managed secrets, network controls, monitoring, dependency scanning and operational review.

### 3e. Event Grid, Logic App and Function

1. Publish Function. Verify POST `https://YOUR-FUNCTION-HOST/api/claims/process` requires a **function-specific key** (`x-functions-key`) and accepts `{"submissionId":"GUID"}`; the Function independently reads private JSON from Blob and writes SQL, returning `{submissionId,claimId,status,message,recipientEmail}`. Never put keys in query strings, Git, screenshots or logs. For a production service prefer Entra-authenticated private endpoint plus managed identity Logic App call; this template uses function key to simplify the sprint.
2. Create Consumption Logic App with an HTTP Request trigger. In Code View import `Deployment/logicapp.workflow.definition.json` as the workflow `definition` (UI may wrap as `{"definition": ..., "parameters": ...}`). Use `logicapp.parameters.example.json` as parameter shape only; supply actual secure values separately. Create Office 365 Outlook API connection using a designated sending account and bind `$connections`. Check connector action path with Designer (Send an email V2). Enable Secure Inputs/Outputs on function and email actions, restrict run history access, and protect the Request trigger callback URL. The template has not been validated by Azure's workflow engine; test in Designer and adjust connector if needed. No actual email has been sent.
3. Save the Logic App, copy its **secret callback URL**. Create Event Grid subscription on Storage Account, event schema Event Grid, endpoint type Web Hook pointing to that URL, event type `Microsoft.Storage.BlobCreated`, subject begins with `/blobServices/default/containers/claims/blobs/requests/`, ends with `.json`. Configure dead-letter storage and diagnostics. Subscription validation handshake is implemented in template.
4. Verify evidence uploads (`evidence/...`) do not trigger workflow. Submit a new claim in Azure mode; observe Processing -> PendingReview or Rejected in MVC after refresh; inspect Logic App run and Function logs, not raw sensitive payloads. Function returns 503 if submission transaction has not committed or temporary storage/SQL failure; Logic App retries with exponential backoff. Reinvoke with same submission ID to confirm idempotent SQL state and single transition history.
5. Notification is sent after successful SQL persistence and only for ValidationPassed/ValidationRejected. Email connector notification is generic and avoids claim financial/details. Notifications may duplicate if events or workflow runs repeat; database update is idempotent, email delivery is not exactly-once. If exactly-once notifications are required, implement durable notification outbox/deduplication.
6. Monitor long-pending submissions and Logic App failures. The existing submit transaction uploads request blob before SQL commit; an event can race the commit, and a failed SQL transaction can orphan a blob. The worker verifies DB records and does not create claims from events, returns 503 for missing rows, and the workflow retries. Reconcile unresolved submissions and orphan blobs; see below. This is not a distributed atomic outbox. For production reliability, add durable outbox/reconciliation automation and operational alerts. Do not delete evidence associated with any existing claim or submission.

Pending diagnostic query (read-only):

```sql
SELECT SubmissionId, ClaimId, RequestBlobName, CreatedAt
FROM dbo.ClaimSubmissions
WHERE Status = 0 AND CreatedAt < DATEADD(minute, -10, SYSUTCDATETIME());
```

For verified pending records, re-run failed Logic App with same event or call protected Function with the same submission ID. Investigate missing blobs and DB errors before replay. Do not blindly change claim status or manually update coverage. Configure dead-letter and operational replay policies. Retention for evidence and claims must be established before real data use.

## 4. Acceptance tests (not yet executed)

Run `python Tests/check_structure.py` from solution root; it verifies project/JSON wiring only. Build both web apps and Function. On a disposable test DB set `CLAIMSPHERE_API_URL`, `CLAIMSPHERE_ADMIN_EMAIL`, `CLAIMSPHERE_ADMIN_PASSWORD` via local environment (no real credentials in scripts), then `python Tests/smoke.py`. Optional mutation run: set `CLAIMSPHERE_ALLOW_TEST_MUTATIONS=YES`, run `python Tests/smoke.py --mutate` (add `--azure` when workflow is connected). The script leaves test records. HTTPS certificate validation is not disabled. If using Python with a separate trust store, import the trusted dev CA into it rather than skipping TLS checks.

Manual test matrix:

| Test | Expected |
| --- | --- |
| MVC starts without SQL connection string | Works with reachable API |
| API stopped, browse protected MVC route | No business CRUD or SQL fallback; fails closed |
| Browser login, refresh, logout | Secure cookie; API issues/validates user JWT; logout clears MVC cookie |
| Expired/invalid token, disabled account, changed security stamp | API returns 401 |
| Policyholder tries another user's policy/claim or admin route | 403/404 |
| Policy/type/user create/edit/delete (where supported) | REST API receives changes; SQL updated once |
| Draft claim create/edit/delete | API only; stale RowVersion conflicts |
| Upload >5 MB/wrong signature, valid file | Reject invalid; valid private blob; download authorized only |
| Submit claim 5,000 under 20,000 policy | Processing -> PendingReview |
| Submit amount over remaining coverage | Rejected at business-rule validation (may be blocked before submission) |
| Reviewer correction and resubmit | New attempt/evidence, old attempt retained |
| Reviewer recommends approval; admin approves 5,000 | Remaining coverage 15,000 |
| Concurrent approvals near same limit | Transaction rechecks available limit; no negative coverage |
| Replay same submission ID | No duplicate SQL changes/status history |
| Logic App retry after transient 503 | Eventual outcome or visible failed run for replay |
| Azure email | Generic notification only after persisted outcome |
| Blob public access attempt | Denied |

File-signature checks alone do not scan uploaded documents for malware; add antivirus/malware scanning, quarantine and retention controls before real-data use. Verify these with test evidence/screenshots before marking delivery complete. No build, runtime, security penetration test or live Azure test was possible in the editing environment.
