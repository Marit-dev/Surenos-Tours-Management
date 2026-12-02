# Modelo entidad-relación

Generado desde las FK efectivamente configuradas en ApplicationDbContext. EntityType/EntityId de AuditLog son referencias descriptivas, sin FK.

En movimientos, TransportServiceId es un vínculo directo exclusivo sin cuenta. Con cuenta, el servicio se obtiene a través de AccountsReceivable o AccountsPayable. No duplicar ambos caminos ni contar dos veces un movimiento. Las FK compuestas a cuentas incluyen Currency.

Migraciones incluidas: 20261202112711_InitialDomainModel, 20261202120416_UniqueUserEmail. UniqueUserEmail no agrega entidades ni FK; marca NormalizedEmail como UK por EmailIndex UNIQUE filtrado (IS NOT NULL). Los campos NULL no quedan sujetos a esa unicidad.

```mermaid
erDiagram
    AccountsPayable {
        decimal_18_2 Amount
        datetimeoffset CreatedAt
        uniqueidentifier CreatedByUserId FK
        nvarchar_200 CreditorName
        varchar_3 Currency
        nvarchar_500 Description
        date DueDate
        uniqueidentifier Id PK
        bit IsVoided
        rowversion RowVersion
        uniqueidentifier TransportServiceId FK
        datetimeoffset UpdatedAt
        uniqueidentifier UpdatedByUserId FK
        nvarchar_500 VoidReason
        datetimeoffset VoidedAt
        uniqueidentifier VoidedByUserId FK
    }
    AccountsReceivable {
        decimal_18_2 Amount
        datetimeoffset CreatedAt
        uniqueidentifier CreatedByUserId FK
        varchar_3 Currency
        date DueDate
        uniqueidentifier Id PK
        bit IsVoided
        rowversion RowVersion
        uniqueidentifier TransportServiceId FK,UK
        datetimeoffset UpdatedAt
        uniqueidentifier UpdatedByUserId FK
        nvarchar_500 VoidReason
        datetimeoffset VoidedAt
        uniqueidentifier VoidedByUserId FK
    }
    AspNetRoleClaims {
        nvarchar ClaimType
        nvarchar ClaimValue
        int Id PK
        uniqueidentifier RoleId FK
    }
    AspNetRoles {
        nvarchar ConcurrencyStamp
        uniqueidentifier Id PK
        nvarchar_256 Name
        nvarchar_256 NormalizedName UK
    }
    AspNetUserClaims {
        nvarchar ClaimType
        nvarchar ClaimValue
        int Id PK
        uniqueidentifier UserId FK
    }
    AspNetUserLogins {
        nvarchar_450 LoginProvider PK
        nvarchar ProviderDisplayName
        nvarchar_450 ProviderKey PK
        uniqueidentifier UserId FK
    }
    AspNetUserRoles {
        uniqueidentifier RoleId PK,FK
        uniqueidentifier UserId PK,FK
    }
    AspNetUserTokens {
        nvarchar_450 LoginProvider PK
        nvarchar_450 Name PK
        uniqueidentifier UserId PK,FK
        nvarchar Value
    }
    AspNetUsers {
        int AccessFailedCount
        nvarchar ConcurrencyStamp
        datetimeoffset CreatedAt
        nvarchar_200 DisplayName
        nvarchar_256 Email
        bit EmailConfirmed
        uniqueidentifier Id PK
        bit IsActive
        bit LockoutEnabled
        datetimeoffset LockoutEnd
        nvarchar_256 NormalizedEmail UK
        nvarchar_256 NormalizedUserName UK
        nvarchar PasswordHash
        nvarchar PhoneNumber
        bit PhoneNumberConfirmed
        nvarchar SecurityStamp
        bit TwoFactorEnabled
        nvarchar_256 UserName
    }
    AuditLogs {
        uniqueidentifier ActorUserId FK
        nvarchar_2000 Description
        uniqueidentifier EntityId
        nvarchar_100 EntityType
        nvarchar_100 EventType
        uniqueidentifier Id PK
        datetimeoffset OccurredAt
    }
    Customers {
        datetimeoffset CreatedAt
        uniqueidentifier CreatedByUserId FK
        nvarchar_254 Email
        nvarchar_100 FirstName
        uniqueidentifier Id PK
        bit IsActive
        nvarchar_100 LastName
        nvarchar_30 Phone
        datetimeoffset UpdatedAt
        uniqueidentifier UpdatedByUserId FK
    }
    Drivers {
        datetimeoffset CreatedAt
        uniqueidentifier CreatedByUserId FK
        nvarchar_100 FirstName
        uniqueidentifier Id PK
        bit IsActive
        nvarchar_100 LastName
        nvarchar_50 LicenseNumber
        nvarchar_30 Phone
        datetimeoffset UpdatedAt
        uniqueidentifier UpdatedByUserId FK
    }
    ExpenseCategories {
        datetimeoffset CreatedAt
        uniqueidentifier CreatedByUserId FK
        uniqueidentifier Id PK
        bit IsActive
        nvarchar_100 Name
        datetimeoffset UpdatedAt
        uniqueidentifier UpdatedByUserId FK
    }
    ExpenseTransactions {
        uniqueidentifier AccountPayableId FK
        decimal_18_2 Amount
        datetimeoffset CreatedAt
        uniqueidentifier CreatedByUserId FK
        varchar_3 Currency FK
        nvarchar_500 Description
        uniqueidentifier ExpenseCategoryId FK
        uniqueidentifier Id PK
        bit IsVoided
        datetimeoffset OccurredAt
        varchar_24 PaymentMethod
        rowversion RowVersion
        uniqueidentifier TransportServiceId FK
        datetimeoffset UpdatedAt
        uniqueidentifier UpdatedByUserId FK
        nvarchar_500 VoidReason
        datetimeoffset VoidedAt
        uniqueidentifier VoidedByUserId FK
    }
    IncomeTransactions {
        uniqueidentifier AccountReceivableId FK
        decimal_18_2 Amount
        datetimeoffset CreatedAt
        uniqueidentifier CreatedByUserId FK
        varchar_3 Currency FK
        nvarchar_500 Description
        uniqueidentifier Id PK
        bit IsVoided
        datetimeoffset OccurredAt
        varchar_24 PaymentMethod
        rowversion RowVersion
        uniqueidentifier TransportServiceId FK
        datetimeoffset UpdatedAt
        uniqueidentifier UpdatedByUserId FK
        nvarchar_500 VoidReason
        datetimeoffset VoidedAt
        uniqueidentifier VoidedByUserId FK
    }
    ServiceLegs {
        datetimeoffset ArrivalAt
        datetimeoffset CreatedAt
        uniqueidentifier CreatedByUserId FK
        datetimeoffset DepartureAt
        nvarchar_200 Destination
        uniqueidentifier DriverId FK
        uniqueidentifier Id PK
        varchar_24 LegType
        nvarchar_200 Origin
        varchar_24 Status
        uniqueidentifier TransportServiceId FK
        datetimeoffset UpdatedAt
        uniqueidentifier UpdatedByUserId FK
        uniqueidentifier VehicleId FK
    }
    TransportServices {
        decimal_18_2 AgreedAmount
        nvarchar_30 Code UK
        datetimeoffset CreatedAt
        uniqueidentifier CreatedByUserId FK
        varchar_3 Currency
        uniqueidentifier CustomerId FK
        uniqueidentifier Id PK
        int PassengerCount
        rowversion RowVersion
        varchar_24 Status
        varchar_24 TripType
        datetimeoffset UpdatedAt
        uniqueidentifier UpdatedByUserId FK
    }
    Vehicles {
        int Capacity
        datetimeoffset CreatedAt
        uniqueidentifier CreatedByUserId FK
        nvarchar_200 Description
        uniqueidentifier Id PK
        bit IsActive
        nvarchar_20 LicensePlate UK
        datetimeoffset UpdatedAt
        uniqueidentifier UpdatedByUserId FK
    }
    AspNetUsers |o--o{ AccountsPayable : "CreatedByUserId"
    AspNetUsers |o--o{ AccountsPayable : "UpdatedByUserId"
    AspNetUsers |o--o{ AccountsPayable : "VoidedByUserId"
    TransportServices |o--o{ AccountsPayable : "TransportServiceId"
    AspNetUsers |o--o{ AccountsReceivable : "CreatedByUserId"
    AspNetUsers |o--o{ AccountsReceivable : "UpdatedByUserId"
    AspNetUsers |o--o{ AccountsReceivable : "VoidedByUserId"
    TransportServices ||--o| AccountsReceivable : "TransportServiceId"
    AspNetRoles ||--o{ AspNetRoleClaims : "RoleId"
    AspNetUsers ||--o{ AspNetUserClaims : "UserId"
    AspNetUsers ||--o{ AspNetUserLogins : "UserId"
    AspNetRoles ||--o{ AspNetUserRoles : "RoleId"
    AspNetUsers ||--o{ AspNetUserRoles : "UserId"
    AspNetUsers ||--o{ AspNetUserTokens : "UserId"
    AspNetUsers |o--o{ AuditLogs : "ActorUserId"
    AspNetUsers |o--o{ Customers : "CreatedByUserId"
    AspNetUsers |o--o{ Customers : "UpdatedByUserId"
    AspNetUsers |o--o{ Drivers : "CreatedByUserId"
    AspNetUsers |o--o{ Drivers : "UpdatedByUserId"
    AspNetUsers |o--o{ ExpenseCategories : "CreatedByUserId"
    AspNetUsers |o--o{ ExpenseCategories : "UpdatedByUserId"
    AccountsPayable |o--o{ ExpenseTransactions : "AccountPayableId_Currency"
    AspNetUsers |o--o{ ExpenseTransactions : "CreatedByUserId"
    AspNetUsers |o--o{ ExpenseTransactions : "UpdatedByUserId"
    AspNetUsers |o--o{ ExpenseTransactions : "VoidedByUserId"
    ExpenseCategories ||--o{ ExpenseTransactions : "ExpenseCategoryId"
    TransportServices |o--o{ ExpenseTransactions : "TransportServiceId"
    AccountsReceivable |o--o{ IncomeTransactions : "AccountReceivableId_Currency"
    AspNetUsers |o--o{ IncomeTransactions : "CreatedByUserId"
    AspNetUsers |o--o{ IncomeTransactions : "UpdatedByUserId"
    AspNetUsers |o--o{ IncomeTransactions : "VoidedByUserId"
    TransportServices |o--o{ IncomeTransactions : "TransportServiceId"
    AspNetUsers |o--o{ ServiceLegs : "CreatedByUserId"
    AspNetUsers |o--o{ ServiceLegs : "UpdatedByUserId"
    Drivers |o--o{ ServiceLegs : "DriverId"
    TransportServices ||--o{ ServiceLegs : "TransportServiceId"
    Vehicles |o--o{ ServiceLegs : "VehicleId"
    AspNetUsers |o--o{ TransportServices : "CreatedByUserId"
    AspNetUsers |o--o{ TransportServices : "UpdatedByUserId"
    Customers ||--o{ TransportServices : "CustomerId"
    AspNetUsers |o--o{ Vehicles : "CreatedByUserId"
    AspNetUsers |o--o{ Vehicles : "UpdatedByUserId"
```

Índices, restricciones CHECK, nulabilidad y claves compuestas en data-dictionary.md. NO ACTION aplica a todas las FK, incluidas las de Identity.
