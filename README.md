# ECommerce Backend

A modern, scalable e-commerce backend API built with .NET and Clean Architecture principles.

## 🏗️ Architecture

This project follows **Clean Architecture** (also known as Onion Architecture) to ensure separation of concerns, maintainability, and testability. The solution is divided into four main layers:

```
src/
├── ECommerceBackend.API/          # Presentation Layer
├── ECommerceBackend.Application/  # Application Layer
├── ECommerceBackend.Domain/       # Domain Layer
└── ECommerceBackend.Infrastructure/ # Infrastructure Layer
```

### Layer Responsibilities

- **Domain Layer**: Contains enterprise business rules, entities, value objects, and domain events. This layer has no dependencies on other layers.

- **Application Layer**: Contains application business rules, use cases, DTOs, and interfaces. Depends only on the Domain layer.

- **Infrastructure Layer**: Contains implementations of interfaces defined in the Application layer, such as database access, external services, and file systems.

- **API Layer**: The entry point for the application. Contains controllers, middleware, and API configuration. Depends on Application and Infrastructure layers.

## 🚀 Features

- RESTful API design
- Clean Architecture implementation
- Entity Framework Core for data persistence
- Dependency Injection
- CQRS pattern support
- Repository pattern
- Unit of Work pattern

## 🛠️ Technologies

- **.NET 8** (or your version)
- **ASP.NET Core Web API**
- **Entity Framework Core**
- **C#**

## 📋 Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) (8.0 or later)
- SQL Server or another supported database
- Visual Studio 2022 / VS Code / Rider

## ⚙️ Installation

1. **Clone the repository**
   ```bash
   git clone https://github.com/YazanMohammad/ECommerceBackend.git
   cd ECommerceBackend
   ```

2. **Restore dependencies**
   ```bash
   dotnet restore
   ```

3. **Update database connection string**
   
   Update the connection string in `src/ECommerceBackend.API/appsettings.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost;Database=ECommerceDB;Trusted_Connection=True;"
     }
   }
   ```

4. **Apply database migrations**
   ```bash
   dotnet ef database update --project src/ECommerceBackend.Infrastructure --startup-project src/ECommerceBackend.API
   ```

5. **Run the application**
   ```bash
   dotnet run --project src/ECommerceBackend.API
   ```

The API will be available at `https://localhost:5001` or `http://localhost:5000`

## 📚 API Documentation

Once the application is running, you can access the Swagger documentation at:
```
https://localhost:5001/swagger
```

## 🏗️ Project Structure

```
ECommerceBackend/
├── src/
│   ├── ECommerceBackend.API/
│   │   ├── Controllers/
│   │   ├── Middleware/
│   │   ├── Program.cs
│   │   └── appsettings.json
│   ├── ECommerceBackend.Application/
│   │   ├── Common/
│   │   ├── DTOs/
│   │   ├── Interfaces/
│   │   ├── Services/
│   │   └── UseCases/
│   ├── ECommerceBackend.Domain/
│   │   ├── Entities/
│   │   ├── ValueObjects/
│   │   ├── Events/
│   │   └── Interfaces/
│   └── ECommerceBackend.Infrastructure/
│       ├── Data/
│       ├── Repositories/
│       └── Services/
├── ecommerce-frontend/
├── ECommerceBackend.slnx
└── README.md
```

## 🧪 Running Tests

```bash
dotnet test
```

## 🔧 Development

### Adding a New Migration

```bash
dotnet ef migrations add MigrationName --project src/ECommerceBackend.Infrastructure --startup-project src/ECommerceBackend.API
```

### Building the Project

```bash
dotnet build
```

### Publishing the Project

```bash
dotnet publish -c Release -o ./publish
```

## 📝 Environment Variables

Create an `appsettings.Development.json` file for local development:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Your-Development-Connection-String"
  }
}
```

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/AmazingFeature`)
3. Commit your changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

## 📄 License

This project is licensed under the MIT License - see the LICENSE file for details.

## 👤 Author

**Yazan Mohammad**
- GitHub: [@YazanMohammad](https://github.com/YazanMohammad)

## 🙏 Acknowledgments

- Clean Architecture by Robert C. Martin
- ASP.NET Core Documentation
- Entity Framework Core Documentation