# Project Setup Guide

This guide provides detailed, step-by-step instructions for setting up the Forex Rate Alerter application in a local development environment.

## Quick start with Docker

```bash
cp .env.example .env   # then fill in DB_PASSWORD, JWT_KEY and FXAPI_KEY
docker compose up --build
```

The web app and API are served at <http://localhost:5000>. The rest of this guide covers running without Docker.

## Prerequisites

Before you begin, ensure you have the following tools installed on your machine:

-   **.NET 8 SDK**: [Download & Install .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0)
-   **SQL Server**: A local instance of SQL Server (e.g., SQL Server Express or SQL Server Developer Edition).
-   **Git**: For cloning the repository.
-   **An IDE or Code Editor**:
    -   Visual Studio 2022
    -   JetBrains Rider
    -   Visual Studio Code with C# extensions

## 1. Clone the Repository

First, clone the project repository to your local machine using Git.

```bash
git clone <your-repository-url>
cd ForexRateAlerter
```

## 2. Configure Application Secrets

This application uses `appsettings.json` and user secrets to manage configuration, ensuring that sensitive data like connection strings and API keys are not committed to source control.

#### a. Set up the Database Connection

The primary database connection string is required. You can set this up using the .NET user secrets manager.

1.  Navigate to the API project directory:
    ```bash
    cd src/ForexRateAlerter.Api
    ```

2.  Initialize user secrets for the project:
    ```bash
    dotnet user-secrets init
    ```

3.  Set the database connection string. **Remember to replace the placeholders** with your actual SQL Server details.

    ```bash
    dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER_NAME;Database=ForexRateAlerterDB;User Id=YOUR_USER_ID;Password=YOUR_PASSWORD;Trusted_Connection=False;Encrypt=True;TrustServerCertificate=True;"
    ```
    *Note: `TrustServerCertificate=True` is often needed for local development without a trusted SSL certificate. For production, proper certificate validation is recommended.*

#### b. Configure JWT Settings

Set the JWT secrets for token generation.

```bash
dotnet user-secrets set "Jwt:Key" "A_VERY_SECURE_AND_LONG_SECRET_KEY_FOR_JWT"
dotnet user-secrets set "Jwt:Issuer" "https://forexratealerter.com"
dotnet user-secrets set "Jwt:Audience" "https://forexratealerter.com"
```

#### c. Configure Email (SMTP) Settings

The application sends email notifications via SMTP. You can use a service like SendGrid, Mailgun, or a local SMTP server (like `smtp4dev` for testing).

```bash
dotnet user-secrets set "Email:SmtpHost" "your_smtp_host"
dotnet user-secrets set "Email:SmtpPort" "587"
dotnet user-secrets set "Email:SmtpUser" "your_smtp_username"
dotnet user-secrets set "Email:SmtpPassword" "your_smtp_password"
dotnet user-secrets set "Email:FromEmail" "noreply@forexratealerter.com"
```

Password reset emails also need the address where users open the app. Without it, no reset emails are sent.

```bash
dotnet user-secrets set "App:BaseUrl" "http://localhost:5173"
```

#### d. Configure the Rate APIs

Hourly rates come from [fxratesapi.com](https://fxratesapi.com). Without these settings no rates are loaded. Keep the trailing slash on the URL.

```bash
dotnet user-secrets set "fxapi:BaseUrl" "https://api.fxratesapi.com/"
dotnet user-secrets set "fxapi:Key" "YOUR_FXRATESAPI_KEY"
dotnet user-secrets set "fxapi:SupportedCurrencies:0" "USD"
dotnet user-secrets set "fxapi:SupportedCurrencies:1" "EUR"
dotnet user-secrets set "fxapi:SupportedCurrencies:2" "GBP"
dotnet user-secrets set "fxapi:SupportedCurrencies:3" "MWK"
dotnet user-secrets set "fxapi:SupportedCurrencies:4" "ZAR"
dotnet user-secrets set "fxapi:SupportedCurrencies:5" "JPY"
dotnet user-secrets set "fxapi:SupportedCurrencies:6" "CAD"
dotnet user-secrets set "fxapi:SupportedCurrencies:7" "AUD"
```

The daily baseline comes from [exchangerate-api.com](https://www.exchangerate-api.com).

```bash
dotnet user-secrets set "ExchangeRateApi:ApiKey" "YOUR_EXCHANGE_RATE_API_KEY"
dotnet user-secrets set "ExchangeRateApi:BaseUrl" "https://v6.exchangerate-api.com/v6"
```

#### e. Turn on console logging

```bash
dotnet user-secrets set "Serilog:WriteTo:0:Name" "Console"
```

## 3. Apply Database Migrations

Once the connection string is configured, you need to create the database and apply the schema using Entity Framework Core migrations.

1.  Ensure you are in the `src/ForexRateAlerter.Api` directory.
2.  Run the following command to apply the migrations:

    ```bash
    dotnet ef database update
    ```
    This command will connect to your SQL Server instance, create the `ForexRateAlerterDB` database (if it doesn't exist), and create all the necessary tables.

The API also applies pending migrations when it starts.

#### Create the first admin

Registration always creates a normal user. Register an account, then promote it in the database and sign in again:

```sql
UPDATE Users SET Role = 2 WHERE Email = 'you@example.com';
```

## 4. Build and Run the Application

Now you are ready to build and run the application.

1.  Navigate back to the solution root directory (or stay in the API directory).
2.  Run the application using the .NET CLI:

    ```bash
    cd ../../ # Navigate back to the root
    dotnet run --project src/ForexRateAlerter.Api/ForexRateAlerter.Api.csproj
    ```

3.  The API will start, and you should see output in your console indicating that it is listening on a specific port (e.g., `http://localhost:5000` or `https://localhost:5001`).

## 5. Access the API Documentation

Once the application is running, you can access the Swagger UI in your web browser to explore and interact with the API endpoints.

-   Navigate to: **`http://localhost:<port>`** (e.g., `http://localhost:5000`)

You will see the Swagger documentation, where you can test the endpoints, including user registration, login, and creating alerts.

## 6. Set Up and Run the Frontend UI

The frontend is a Vue 3 application built with Vite and styled with Tailwind CSS.

### Prerequisites

Ensure you have **Node.js** (version 20.19.0 or higher) and **pnpm** installed:

```bash
# Install pnpm globally (if not already installed)
npm install -g pnpm

# Verify installation
pnpm --version
```

### Installation and Running

1. Navigate to the Web project directory:

    ```bash
    cd src/ForexRateAlerter.Web
    ```

2. Install dependencies using pnpm:

    ```bash
    pnpm install
    ```

3. Start the development server:

    ```bash
    pnpm run dev
    ```

4. The UI will be available at:

    ```
    http://localhost:5173/
    ```

### Accessing the Application

Once both the API and UI are running:

-   **Frontend**: [http://localhost:5173](http://localhost:5173) - Register, login, and manage your forex rate alerts
-   **Backend API**: [http://localhost:5000](http://localhost:5000) - Swagger API documentation
-   **Vue DevTools**: Press `Alt+Shift+D` in the browser to access Vue DevTools for debugging

### Building for Production

To create a production build:

```bash
pnpm run build
```

The optimized assets will be generated in the `dist/` directory.

### Previewing the Production Build

To preview the production build locally:

```bash
pnpm run preview
```

## 7. Running Tests

The solution includes unit and integration tests to ensure system reliability.

### Running All Tests

To run all tests in the solution:

```bash
dotnet test
```

### Running SMTP Integration Tests

To specifically test the SMTP connectivity (ensuring your email settings are correct):

```bash
dotnet test src/ForexRateAlerter.Tests/ForexRateAlerter.Tests.csproj --filter "FullyQualifiedName~EmailServiceIntegrationTests.SendTestEmail_Should_Succeed"
```

*Note: The integration tests use the credentials configured in the test project's `appsettings.json` or environment variables.*

---

You have now successfully set up and launched the complete Forex Rate Alerter application with both backend API and frontend UI.
