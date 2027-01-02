<div align="center">

# ≡ƒÅó SocietyHub (.NET)
### Residential society management with ASP.NET Core and React

![React](https://img.shields.io/badge/React-18-61DAFB?logo=react&logoColor=black)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![MySQL](https://img.shields.io/badge/MySQL-8-4479A1?logo=mysql&logoColor=white)

</div>

---

## Γ£¿ Features

| Admin | Resident |
|---|---|
| Manage residents and staff | View own dues and print receipts |
| Bill all residents at once | Raise and track complaints |
| Post notices and events | Book clubhouse, gym, pool or lawn |
| Record visitor payments and parking | Add visitors and change password |

## ≡ƒº⌐ Architecture

```mermaid
flowchart LR
  UI[React + Vite] --> P{Vite proxy}
  P --> A[Auth 5001] --> DA[(auth DB)]
  P --> B[Billing 5002] --> DB[(billing DB)]
  P --> C[Community 5003] --> DC[(community DB)]
  P --> S[Security 5004] --> DS[(security DB)]
```

## ≡ƒ¢á∩╕Å Tech stack

| Layer | Technology |
|---|---|
| Frontend | React, Vite |
| Backend | C#, ASP.NET Core 10 minimal APIs |
| Data access | Dapper, MySqlConnector |
| Database | MySQL, one per service |
| Security | Cookie authentication, PBKDF2 password hashing, role checks |

## ≡ƒÜÇ Run on Windows

Requires the .NET 10 SDK, Node 20+ and MySQL 8.

1. In the MySQL command line, started in the project folder, run `source db/setup.sql`
2. Create `societyhub.properties` in your user folder:
   ```properties
   db.password=your_mysql_password
   admin.password=your_admin_password
   ```
3. Run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File run.ps1
   ```
4. Open `http://localhost:5173` and log in as `admin@example.com`

## ≡ƒö¡ Future scope
Entity Framework Core, API gateway, email notifications, online payments and automated tests.