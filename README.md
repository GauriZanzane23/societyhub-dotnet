<div align="center">

# SocietyHub (.NET)
### Residential society management with ASP.NET Core and React

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![React](https://img.shields.io/badge/React-18-61DAFB?logo=react&logoColor=black)
![MySQL](https://img.shields.io/badge/MySQL-8-4479A1?logo=mysql&logoColor=white)

</div>

## Features

| Admin | Resident |
|---|---|
| Manage residents and staff | View own dues and print receipts |
| Bill all residents at once | Raise and track complaints |
| Post notices and events | Book clubhouse, gym, pool or lawn |
| Record visitor payments and parking | Add visitors and change password |

## Architecture

```mermaid
flowchart LR
  UI[React + Vite] --> P{Vite proxy}
  P --> A[Auth 5001] --> DA[(auth DB)]
  P --> B[Billing 5002] --> DB[(billing DB)]
  P --> C[Community 5003] --> DC[(community DB)]
  P --> S[Security 5004] --> DS[(security DB)]
```

## Tech Stack

| Layer | Technology |
|---|---|
| Frontend | React, Vite |
| Backend | C#, ASP.NET Core 10 |
| Data access | Dapper, MySqlConnector |
| Database | MySQL, one per service |
| Security | Cookie authentication, PBKDF2 hashing, role checks |

## Run on Windows

1. In the MySQL command line, run `source db/setup.sql`
2. Set `db.password` and `admin.password` in `societyhub.properties` in your user folder
3. Run `powershell -ExecutionPolicy Bypass -File run.ps1`
4. Open http://localhost:5173
