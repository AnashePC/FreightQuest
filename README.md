# FreightQuest — Part 2 Setup Instructions

## Prerequisites
- Visual Studio 2022
- SQL Server LocalDB (included with Visual Studio)
- .NET 8 SDK

## Steps to run

### 1. Open the solution
Open `FreightQuest.sln` in Visual Studio.

### 2. Create the database migration
Open the **Package Manager Console** (Tools > NuGet Package Manager > Package Manager Console).
Make sure the default project is set to `FreightQuest.Web`, then run:

```
Add-Migration InitialCreate
Update-Database
```

This creates the SQL Server database with all three tables (Clients, Contracts, ServiceRequests)
and the indexes defined in AppDbContext.

### 3. Run the application
Press F5 or click the green play button. The browser will open at the dashboard.

### 4. Run the tests
Open the **Test Explorer** (Test > Test Explorer) and click **Run All**.
All tests should show green. Take a screenshot for your submission.

## Project Structure

```
FreightQuest.sln
├── FreightQuest.Web/          ASP.NET Core MVC application
│   ├── Models/                Client, Contract, ServiceRequest
│   ├── Data/                  AppDbContext (EF Core)
│   ├── Services/              ContractService (Observer)
│   │                          CurrencyService (Strategy)
│   │                          ServiceRequestFactory (Factory Method)
│   │                          FileService (PDF upload)
│   ├── Controllers/           ClientsController, ContractsController
│   │                          ServiceRequestsController, HomeController
│   └── Views/                 Razor views for all entities
└── FreightQuest.Tests/        xUnit test project
    └── FreightQuestTests.cs   Currency, File, Workflow, Observer tests
```

## Design Patterns Implemented

| Pattern | Location | Purpose |
|---|---|---|
| Observer | ContractService + ContractObservers.cs | Notifies ComplianceLogger and NotificationService when contract status changes |
| Strategy | CurrencyService.cs | Swaps between live ExchangeRate API and fallback rate at runtime |
| Factory Method | ServiceRequestFactory.cs | Creates ServiceRequests and enforces workflow validation (no Expired/OnHold contracts) |

## Currency API
Uses `open.er-api.com` — free tier, no API key required.
Fallback rate of R18.50 per USD is used if the API is unavailable.

## File Upload
- Only `.pdf` files accepted (validated by extension and MIME type)
- Files saved to `wwwroot/uploads/` with a UUID filename to prevent overwrites
- Download link shown on Contract Details page
