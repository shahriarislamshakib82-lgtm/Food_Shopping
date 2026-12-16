# FoodShoppingApp — .NET 10

A food shopping web application built with ASP.NET Core MVC, ASP.NET Core Identity, Entity Framework Core, and SQL Server.

## Runtime and SDK

- Target framework: **.NET 10**
- Recommended SDK: **10.0.405 or later in the .NET 10 feature band**
- ASP.NET Core / EF Core packages: **10.0.16**

Download the current .NET 10 SDK from:
https://dotnet.microsoft.com/en-us/download/dotnet/10.0

## Features included

### Customer
- Register and log in
- Browse products and view product details
- Search products by name or description
- Filter products by category
- Add products to cart and remove them
- Apply active percentage discount codes
- Checkout with Cash on Delivery
- View order history and print an invoice

### Admin
- Admin login and role-protected dashboard
- Product create, edit, list and delete
- Category create, edit, list and delete
- Discount coupon create, edit, activate/deactivate and delete
- View customer orders and update order status

## Requirements

1. .NET 10 SDK
2. SQL Server LocalDB (`(localdb)\MSSQLLocalDB`) or another SQL Server instance
3. Visual Studio Code or Visual Studio

## Database connection

The default connection string in `appsettings.json` uses:

`Server=(localdb)\MSSQLLocalDB;Database=FoodShoppingDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True`

If your SQL Server instance has a different name, update `ConnectionStrings:DefaultConnection` in `appsettings.json`, or set the environment variable:

PowerShell:
```powershell
$env:ConnectionStrings__DefaultConnection = "Server=YOUR_SERVER;Database=FoodShoppingDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
```

The existing SQL Server migrations are kept under `Migrations/`. In Development, the application applies these migrations automatically at startup.

## First Admin account

There is no default Admin password in the source code. Create the initial Admin using environment variables before the first run:

```powershell
$env:SeedAdmin__Email = "admin@example.com"
$env:SeedAdmin__Password = "Use-A-Strong-Password-123!"
```

Start the app. The first Admin account and the `Admin` role will be created if they do not already exist. After the first run, you can clear those variables:

```powershell
Remove-Item Env:SeedAdmin__Email
Remove-Item Env:SeedAdmin__Password
```

Only a signed-in Admin can create additional Admin accounts.

## Restore, build and run

Open a terminal in the folder containing `FoodShoppingApp.csproj`. In PowerShell, from the extracted project root, use:

```powershell
dotnet --info
dotnet restore
dotnet build
dotnet run --project .\FoodShoppingApp\FoodShoppingApp.csproj --launch-profile https
```

Use the HTTPS URL printed in the terminal (normally `https://localhost:7161`). Keep the terminal open while testing the website.

## Important scope notes

- Payment is **Cash on Delivery only**. No online payment gateway is configured; that requires a merchant account and API credentials.
- Product inventory/stock tracking and shipping-address capture are not included in the original application.
- The current checkout supports Cash on Delivery; it does not collect a delivery address or phone number yet.
- The project has been upgraded to .NET 10 and its source-level issues have been addressed, but it must still be built and tested on a machine with the .NET 10 SDK and a working SQL Server instance before deployment.


## Managing your food menu

1. Sign in using an account assigned to the `Admin` role.
2. Open **Admin Dashboard → Products & menu → Add menu item**.
3. Enter the food name, choose a category, set the price in BDT, and upload a JPG, PNG, WEBP or GIF photo (maximum 5 MB). An image URL can be used instead.
4. Save the item. It will appear in the customer-facing Explore Menu.

Create at least one category first under **Admin Dashboard → Categories**. Uploaded menu photos are stored in `wwwroot/uploads/products`; the application validates the file type and limits each image to 5 MB.

The project keeps the existing SQL Server database schema for menu photos by storing uploaded files under `wwwroot/uploads/products` and saving their relative paths in `Products.ImageUrl`. No database column is added for uploads.


## Food film videos

The three homepage food-film videos (pizza, burger and kitchen reel) are configured to autoplay silently when they enter the visible area, loop continuously, and pause when scrolled out of view. This saves bandwidth and avoids playing videos in the background. Browsers may still block autoplay because of device power-saving, data-saving or user accessibility settings; if that happens, an on-screen **Tap to play** button appears.

The MP4 files were re-encoded as H.264 720×1280, silent, web-optimized videos to reduce page loading time. The videos are stored in `wwwroot/videos`.
