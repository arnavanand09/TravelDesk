# TravelDesk

TravelDesk is a full-stack web application designed to streamline and manage employee travel requests within an organization. It provides a clear workflow for employees to submit requests, for managers to approve or reject them, and for a travel administration team to handle the booking and logistics.

## Features

- **Role-Based Access Control**: Separate interfaces and permissions for Employees, Managers, and Travel Administrators.
- **User Authentication**: Secure JWT (JSON Web Token) based authentication.
- **Travel Request Workflow**:
  - Employees can create, submit, and track the status of their travel requests.
  - Managers can view, approve, or reject pending requests for their team members.
  - Travel Admins can view approved requests and manage the booking process.
- **File Management**: Upload and attach travel documents (e.g., tickets, visas) and booking confirmations.
- **Dashboard Views**: At-a-glance dashboards for each user role to quickly see pending tasks and relevant information.

## Technology Stack

- **Backend**:
  - C# with ASP.NET Core 8
  - Entity Framework Core 8
  - Microsoft SQL Server
  - JWT Bearer Authentication
  - Swashbuckle for API documentation (Swagger/OpenAPI)

- **Frontend**:
  - Angular 20
  - TypeScript
  - Tailwind CSS

## Prerequisites

Before you begin, ensure you have the following installed:

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js](https://nodejs.org/) (LTS version recommended)
- [Angular CLI](https://angular.io/cli) (`npm install -g @angular/cli`)
- [Microsoft SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (e.g., Express or Developer edition)

## Getting Started

### 1. Backend Setup

1.  **Navigate to the backend directory:**
    ```bash
    cd backend
    ```

2.  **Configure Database:**
    - Open `appsettings.Development.json`.
    - Modify the `DefaultConnection` string to point to your local SQL Server instance.

3.  **Install Dependencies:**
    ```bash
    dotnet restore
    ```

4.  **Apply Database Migrations:**
    This will create the database and schema based on the project's models.
    ```bash
    dotnet ef database update
    ```

5.  **Run the Backend Server:**
    ```bash
    dotnet run
    ```
    The API will be running on the ports specified in `Properties/launchSettings.json` (e.g., `https://localhost:7123`). You can view the API documentation via Swagger at `/swagger`.

### 2. Frontend Setup

1.  **Navigate to the frontend directory:**
    ```bash
    cd frontend
    ```

2.  **Install Dependencies:**
    ```bash
    npm install
    ```

3.  **Run the Frontend Application:**
    ```bash
    npm start
    ```
    The application will be available in your browser at `http://localhost:4200/`.

## Running the Project with Docker

This project can be easily run using Docker Compose, which will set up the SQL Server database, the .NET backend, and the Angular frontend.

### Prerequisites

*   [Docker Desktop](https://www.docker.com/products/docker-desktop) installed and running on your machine.

### Steps to Run the Application

1.  **Navigate to the project's root directory** in your terminal or command prompt. This is the directory containing `docker-compose.yml`.

2.  **Build and start all services** using Docker Compose:
    ```bash
    docker-compose up --build
    ```
    *   The `--build` flag ensures that Docker images for your backend and frontend are built (or rebuilt if changes are detected) before starting the containers.

3.  **Access the Application:**
    Once the services are up and running (you'll see logs from all three services in your terminal), you can access the application:
    *   **Frontend (Web UI):** Open your web browser and go to `http://localhost:4200`
    *   **Backend API:** You can access the backend API directly at `http://localhost:7072`

### Connecting to the Database (Optional)

If you need to connect to the SQL Server database running in Docker using SQL Server Management Studio (SSMS) or another client:

*   **Server name:** `localhost,1433`
*   **Authentication:** SQL Server Authentication
*   **Login:** `sa`
*   **Password:** The password you set in your `docker-compose.yml` file for the `db` service (e.g., `Password@123` or your strong password).

### Stopping the Application

To stop the running Docker containers:

*   In the terminal where `docker-compose up` is running, press `Ctrl + C`.
*   To stop and remove the containers, networks, and volumes (except for the persistent `mssql_data` volume), run:
    ```bash
    docker-compose down
    ```