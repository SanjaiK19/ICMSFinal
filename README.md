# ClaimSphere — MVC → REST API → Azure

Updated from the supplied `InsuranceClaimManagement-sanjai.zip` (branch `sanjai`, commit in ZIP comment `ddbcffaccc9abc8c1385d51b47e41127b64412d0`). Existing Razor views, business services, entity models and EF migrations retained. No Azure resources have been provisioned and no GitHub commits have been made. See `Deployment/SETUP.md` for the complete local and Azure setup, `Tests/check_structure.py` for static checks and `Tests/smoke.py` for an executable integration smoke test.

## Architecture

```mermaid
flowchart TD
    B[Browser / Razor views] --> M[MVC Web App / cookie]
    M -->|HTTPS + user JWT| A[API Web App / Identity and role checks]
    A --> C[Core services / EF Core]
    C --> S[(Azure SQL)]
    C --> P[Private Blob Storage]
    P -->|requests/*.json only| E[Event Grid]
    E --> L[Logic App]
    L -->|HTTPS / submission ID| F[Azure Function]
    F -->|Read request and evidence| P
    F -->|Transactional validation outcome| S
    F --> L
    L --> N[Email notification]
```

MVC implements the existing six service interfaces through 31 HTTP proxy methods. MVC never registers a DbContext, Identity user store, storage service, or concrete business service. The API owns application authentication, role/ownership validation and business CRUD. The Function has a narrow processing role and writes the asynchronous outcome to SQL. Core is a shared DLL, not a separately hosted web app.

The original requirement document explicitly calls for .NET 9 and **one Web App with MVC and services together**. This branch follows the requested two-Web-App separation instead; obtain trainer approval. The training package retains .NET 9, which ended support 2026-11-10. Use the separately provided .NET 10 LTS candidate for Azure production planning, not the .NET 9 training package. See https://dotnet.microsoft.com/en-us/platform/support/policy and https://learn.microsoft.com/en-us/azure/azure-functions/dotnet-isolated-process-guide.

## Verification status

Static structure check run successfully; C# build, NuGet restore, EF migration, smoke test, Azure workflow validation and deployment not executed in the editing environment (no .NET SDK and no Azure subscription access). Review the setup checklist and build before deploying. This is a source-level deployment candidate, not a certified production release.
