# Tanzi's Restaurant

A full-stack restaurant ordering portfolio project built with ASP.NET Core 10, C#, Entity Framework Core, SQL Server, and a responsive HTML/CSS/JavaScript frontend.

## What it demonstrates

- A responsive, filterable menu backed by SQL Server and seeded with sample dishes.
- Product image fallbacks if a remote food photo cannot be loaded.
- A shopping basket and validated pickup/delivery order form. Menu names and prices are recalculated by the server, and submitted orders are saved with item and price snapshots.
- A manager dashboard with rate-limited sign-in, protected menu create/edit/availability controls, recent orders, and order-status updates.
- EF Core migrations, API input validation, cookie authentication, and password hashing.

The public preview is static: it loads sample menu data, lets visitors try the basket and form validation, and never sends or saves form details. The local ASP.NET app stores demo orders in SQL Server. Neither version collects payments or sends restaurant notifications.

## Run locally on Windows

You need the .NET 10 SDK and a running SQL Server instance. The development connection string in `server/appsettings.Development.json` is configured for the local SQL Server Express instance named `SQLEXPRESS`.

1. In VS Code, open the repository folder and open **Terminal → New Terminal**.
2. From the repository root, set a private manager password. Replace the sample value with your own strong password; do not commit it:

   ```powershell
   dotnet user-secrets set "Manager:Password" "Replace-this-with-your-own-strong-password" --project .\server\Restaurant.csproj
   ```

   The default manager username is `manager`. You can set a different one privately with:

   ```powershell
   dotnet user-secrets set "Manager:Username" "your-manager-name" --project .\server\Restaurant.csproj
   ```

3. Start the app from the repository root:

   ```powershell
   npm run dev
   ```

   This runs `dotnet run --project .\server\Restaurant.csproj --launch-profile http`. The first launch applies the checked-in EF Core migration and adds sample menu items to the `RestaurantDb` database. Keep the terminal open while using the app.

4. Open **http://localhost:5070** in your browser for the menu and order form. Open **http://localhost:5070/manager.html** and sign in with the username and password you set above.
5. Press **Ctrl+C** in the terminal to stop the server.

## Public portfolio preview

The existing recruiter URL, <https://jaybhuiyan.github.io/Restaurant/>, serves the updated responsive static preview from the root `index.html` and `preview/` assets. The menu and basket are interactive. The order form is for demonstration only; it sends and stores no submitted information. Use sample details, not personal information.

The C# API, manager dashboard, and SQL Server integration are in `server/`. GitHub Pages cannot run ASP.NET or SQL Server. To make ordering and manager features available to recruiters, deploy the backend and database to a web host and connect the static preview to it; this will require a separate deployment and may have hosting costs.

The full database-connected app runs from `server/wwwroot` through ASP.NET Core when launched locally. The sample SQL Server connection string is development-only.

## Database and migrations

Configure another SQL Server connection with the `ConnectionStrings:RestaurantDb` setting in user secrets or an environment-specific settings provider. Avoid committing production credentials.

After changing an EF Core model, create and apply a migration from the repository root:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef migrations add DescribeYourChange --project .\server\Restaurant.csproj --startup-project .\server\Restaurant.csproj --output-dir Data\Migrations
dotnet tool run dotnet-ef database update --project .\server\Restaurant.csproj --startup-project .\server\Restaurant.csproj
```

## Useful commands

```powershell
dotnet build .\server\Restaurant.csproj
dotnet list .\server\Restaurant.csproj package --vulnerable --include-transitive
```
