# Diccionario de datos

Generado desde el modelo de diseño real de ApplicationDbContext mediante database/tools/ModelDocumentation. Incluye 11 tablas de dominio y 7 de Identity. __EFMigrationsHistory se detalla al final.

Guid de dominio se asigna en C#, sin NEWID() predeterminado SQL. Fechas UTC se inicializan en C# y tienen respaldo SQL donde se indica. Enumeraciones almacenadas como texto. No hay columnas de saldo. Reglas transaccionales pendientes en business-rules.md.

Migraciones incluidas en el modelo: 20261202112711_InitialDomainModel, 20261202120416_UniqueUserEmail.

UniqueUserEmail convierte EmailIndex en UNIQUE sobre AspNetUsers.NormalizedEmail, filtrado por IS NOT NULL. La unicidad corresponde al correo normalizado de Identity, no a Email sin normalizar. El filtro permite múltiples NULL para compatibilidad con el esquema original; las altas mediante la API exigen correo válido y único.


## AccountsPayable

Entidad: AccountPayable.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| Amount | Importe original positivo; no representa un saldo. | decimal(18,2) | 18,2 | No | No | — | CK_AccountsPayable_Amount: [Amount] > 0 | — | — |
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| CreatedByUserId | Usuario creador; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_AccountsPayable_AspNetUsers_CreatedByUserId → AspNetUsers(Id) | — | IX_AccountsPayable_CreatedByUserId (CreatedByUserId) | — |
| CreditorName | Nombre del acreedor; sin catálogo especializado de proveedores. | nvarchar(200) | 200 | No | No | — | CK_AccountsPayable_CreditorName: LEN(LTRIM(RTRIM([CreditorName]))) > 0 | — | — |
| Currency | DOP o USD, almacenada como texto con comparación binaria. | varchar(3) | 3 | No | No | — | CK_AccountsPayable_Currency: [Currency] IN ('DOP', 'USD'); AK AK_AccountsPayable_Id_Currency (Id, Currency); Collation Latin1_General_100_BIN2 | AK_AccountsPayable_Id_Currency (Id, Currency) AK UNIQUE | — |
| Description | Descripción o resumen del registro. | nvarchar(500) | 500 | No | No | — | CK_AccountsPayable_Description: LEN(LTRIM(RTRIM([Description]))) > 0 | — | — |
| DueDate | Fecha de vencimiento opcional, sin zona horaria. | date | — | Sí | No | — | — | — | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | AK AK_AccountsPayable_Id_Currency (Id, Currency) | PK_AccountsPayable (Id) PK; AK_AccountsPayable_Id_Currency (Id, Currency) AK UNIQUE | — |
| IsVoided | Anulación lógica que conserva importe e historial. | bit | — | No | No | — | CK_AccountsPayable_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | 0 |
| RowVersion | Token de concurrencia generado por SQL Server; no es una fecha. | rowversion | — | No | No | — | Token de concurrencia | — | — |
| TransportServiceId | Servicio asociado; en movimientos es vínculo directo exclusivo sin cuenta. | uniqueidentifier | — | Sí | No | FK_AccountsPayable_TransportServices_TransportServiceId → TransportServices(Id) | — | IX_AccountsPayable_TransportServiceId (TransportServiceId) | — |
| UpdatedAt | Última actualización registrada por métodos del dominio. | datetimeoffset | — | Sí | No | — | CK_AccountsPayable_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | — | — |
| UpdatedByUserId | Usuario de última actualización; NULL si fue del sistema o no hubo cambios. | uniqueidentifier | — | Sí | No | FK_AccountsPayable_AspNetUsers_UpdatedByUserId → AspNetUsers(Id) | CK_AccountsPayable_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | IX_AccountsPayable_UpdatedByUserId (UpdatedByUserId) | — |
| VoidReason | Motivo obligatorio al anular. | nvarchar(500) | 500 | Sí | No | — | CK_AccountsPayable_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | — |
| VoidedAt | Instante UTC de anulación. | datetimeoffset | — | Sí | No | — | CK_AccountsPayable_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | — |
| VoidedByUserId | Usuario que anula; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_AccountsPayable_AspNetUsers_VoidedByUserId → AspNetUsers(Id) | CK_AccountsPayable_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | IX_AccountsPayable_VoidedByUserId (VoidedByUserId) | — |

- FK FK_AccountsPayable_AspNetUsers_CreatedByUserId: (CreatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_AccountsPayable_TransportServices_TransportServiceId: (TransportServiceId) → TransportServices; ON DELETE NO ACTION.
- FK FK_AccountsPayable_AspNetUsers_UpdatedByUserId: (UpdatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_AccountsPayable_AspNetUsers_VoidedByUserId: (VoidedByUserId) → AspNetUsers; ON DELETE NO ACTION.


## AccountsReceivable

Entidad: AccountReceivable.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| Amount | Importe original positivo; no representa un saldo. | decimal(18,2) | 18,2 | No | No | — | CK_AccountsReceivable_Amount: [Amount] > 0 | — | — |
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| CreatedByUserId | Usuario creador; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_AccountsReceivable_AspNetUsers_CreatedByUserId → AspNetUsers(Id) | — | IX_AccountsReceivable_CreatedByUserId (CreatedByUserId) | — |
| Currency | DOP o USD, almacenada como texto con comparación binaria. | varchar(3) | 3 | No | No | — | CK_AccountsReceivable_Currency: [Currency] IN ('DOP', 'USD'); AK AK_AccountsReceivable_Id_Currency (Id, Currency); Collation Latin1_General_100_BIN2 | AK_AccountsReceivable_Id_Currency (Id, Currency) AK UNIQUE | — |
| DueDate | Fecha de vencimiento opcional, sin zona horaria. | date | — | Sí | No | — | — | — | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | AK AK_AccountsReceivable_Id_Currency (Id, Currency) | PK_AccountsReceivable (Id) PK; AK_AccountsReceivable_Id_Currency (Id, Currency) AK UNIQUE | — |
| IsVoided | Anulación lógica que conserva importe e historial. | bit | — | No | No | — | CK_AccountsReceivable_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | 0 |
| RowVersion | Token de concurrencia generado por SQL Server; no es una fecha. | rowversion | — | No | No | — | Token de concurrencia | — | — |
| TransportServiceId | Servicio asociado; en movimientos es vínculo directo exclusivo sin cuenta. | uniqueidentifier | — | No | No | FK_AccountsReceivable_TransportServices_TransportServiceId → TransportServices(Id) | — | IX_AccountsReceivable_TransportServiceId (TransportServiceId) UNIQUE | — |
| UpdatedAt | Última actualización registrada por métodos del dominio. | datetimeoffset | — | Sí | No | — | CK_AccountsReceivable_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | — | — |
| UpdatedByUserId | Usuario de última actualización; NULL si fue del sistema o no hubo cambios. | uniqueidentifier | — | Sí | No | FK_AccountsReceivable_AspNetUsers_UpdatedByUserId → AspNetUsers(Id) | CK_AccountsReceivable_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | IX_AccountsReceivable_UpdatedByUserId (UpdatedByUserId) | — |
| VoidReason | Motivo obligatorio al anular. | nvarchar(500) | 500 | Sí | No | — | CK_AccountsReceivable_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | — |
| VoidedAt | Instante UTC de anulación. | datetimeoffset | — | Sí | No | — | CK_AccountsReceivable_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | — |
| VoidedByUserId | Usuario que anula; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_AccountsReceivable_AspNetUsers_VoidedByUserId → AspNetUsers(Id) | CK_AccountsReceivable_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | IX_AccountsReceivable_VoidedByUserId (VoidedByUserId) | — |

- FK FK_AccountsReceivable_AspNetUsers_CreatedByUserId: (CreatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_AccountsReceivable_TransportServices_TransportServiceId: (TransportServiceId) → TransportServices; ON DELETE NO ACTION.
- FK FK_AccountsReceivable_AspNetUsers_UpdatedByUserId: (UpdatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_AccountsReceivable_AspNetUsers_VoidedByUserId: (VoidedByUserId) → AspNetUsers; ON DELETE NO ACTION.


## AspNetRoleClaims

Entidad: IdentityRoleClaim`1.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| ClaimType | Tipo de claim de Identity. | nvarchar(max) | max | Sí | No | — | — | — | — |
| ClaimValue | Valor del claim. | nvarchar(max) | max | Sí | No | — | — | — | — |
| Id | Identificador del registro. | int | — | No | Sí | — | — | PK_AspNetRoleClaims (Id) PK | IDENTITY(1,1) |
| RoleId | Rol de Identity. | uniqueidentifier | — | No | No | FK_AspNetRoleClaims_AspNetRoles_RoleId → AspNetRoles(Id) | — | IX_AspNetRoleClaims_RoleId (RoleId) | — |

- FK FK_AspNetRoleClaims_AspNetRoles_RoleId: (RoleId) → AspNetRoles; ON DELETE NO ACTION.


## AspNetRoles

Entidad: IdentityRole`1.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| ConcurrencyStamp | Token de concurrencia de Identity. | nvarchar(max) | max | Sí | No | — | Token de concurrencia | — | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_AspNetRoles (Id) PK | — |
| Name | Nombre de categoría o rol de Identity, según tabla. | nvarchar(256) | 256 | Sí | No | — | — | — | — |
| NormalizedName | Nombre de rol normalizado. | nvarchar(256) | 256 | Sí | No | — | — | RoleNameIndex (NormalizedName) UNIQUE WHERE [NormalizedName] IS NOT NULL | — |



## AspNetUserClaims

Entidad: IdentityUserClaim`1.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| ClaimType | Tipo de claim de Identity. | nvarchar(max) | max | Sí | No | — | — | — | — |
| ClaimValue | Valor del claim. | nvarchar(max) | max | Sí | No | — | — | — | — |
| Id | Identificador del registro. | int | — | No | Sí | — | — | PK_AspNetUserClaims (Id) PK | IDENTITY(1,1) |
| UserId | Usuario de Identity. | uniqueidentifier | — | No | No | FK_AspNetUserClaims_AspNetUsers_UserId → AspNetUsers(Id) | — | IX_AspNetUserClaims_UserId (UserId) | — |

- FK FK_AspNetUserClaims_AspNetUsers_UserId: (UserId) → AspNetUsers; ON DELETE NO ACTION.


## AspNetUserLogins

Entidad: IdentityUserLogin`1.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| LoginProvider | Proveedor de acceso externo. | nvarchar(450) | 450 | No | Sí | — | — | PK_AspNetUserLogins (LoginProvider, ProviderKey) PK | — |
| ProviderDisplayName | Nombre visible del proveedor. | nvarchar(max) | max | Sí | No | — | — | — | — |
| ProviderKey | Clave del proveedor externo. | nvarchar(450) | 450 | No | Sí | — | — | PK_AspNetUserLogins (LoginProvider, ProviderKey) PK | — |
| UserId | Usuario de Identity. | uniqueidentifier | — | No | No | FK_AspNetUserLogins_AspNetUsers_UserId → AspNetUsers(Id) | — | IX_AspNetUserLogins_UserId (UserId) | — |

- FK FK_AspNetUserLogins_AspNetUsers_UserId: (UserId) → AspNetUsers; ON DELETE NO ACTION.


## AspNetUserRoles

Entidad: IdentityUserRole`1.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| RoleId | Rol de Identity. | uniqueidentifier | — | No | Sí | FK_AspNetUserRoles_AspNetRoles_RoleId → AspNetRoles(Id) | — | PK_AspNetUserRoles (UserId, RoleId) PK; IX_AspNetUserRoles_RoleId (RoleId) | — |
| UserId | Usuario de Identity. | uniqueidentifier | — | No | Sí | FK_AspNetUserRoles_AspNetUsers_UserId → AspNetUsers(Id) | — | PK_AspNetUserRoles (UserId, RoleId) PK | — |

- FK FK_AspNetUserRoles_AspNetRoles_RoleId: (RoleId) → AspNetRoles; ON DELETE NO ACTION.
- FK FK_AspNetUserRoles_AspNetUsers_UserId: (UserId) → AspNetUsers; ON DELETE NO ACTION.


## AspNetUserTokens

Entidad: IdentityUserToken`1.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| LoginProvider | Proveedor de acceso externo. | nvarchar(450) | 450 | No | Sí | — | — | PK_AspNetUserTokens (UserId, LoginProvider, Name) PK | — |
| Name | Nombre del token de Identity. | nvarchar(450) | 450 | No | Sí | — | — | PK_AspNetUserTokens (UserId, LoginProvider, Name) PK | — |
| UserId | Usuario de Identity. | uniqueidentifier | — | No | Sí | FK_AspNetUserTokens_AspNetUsers_UserId → AspNetUsers(Id) | — | PK_AspNetUserTokens (UserId, LoginProvider, Name) PK | — |
| Value | Valor de token de Identity; sin datos sembrados. | nvarchar(max) | max | Sí | No | — | — | — | — |

- FK FK_AspNetUserTokens_AspNetUsers_UserId: (UserId) → AspNetUsers; ON DELETE NO ACTION.


## AspNetUsers

Entidad: ApplicationUser.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| AccessFailedCount | Intentos fallidos de Identity. | int | — | No | No | — | — | — | — |
| ConcurrencyStamp | Token de concurrencia de Identity. | nvarchar(max) | max | Sí | No | — | Token de concurrencia | — | — |
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| DisplayName | Nombre visible del usuario administrativo. | nvarchar(200) | 200 | No | No | — | — | — | — |
| Email | Correo electrónico. | nvarchar(256) | 256 | Sí | No | — | — | — | — |
| EmailConfirmed | Confirmación de correo de Identity. | bit | — | No | No | — | — | — | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_AspNetUsers (Id) PK | — |
| IsActive | Disponibilidad lógica; no elimina historial. | bit | — | No | No | — | — | — | 1 |
| LockoutEnabled | Habilita bloqueo de Identity. | bit | — | No | No | — | — | — | — |
| LockoutEnd | Fin del bloqueo de Identity. | datetimeoffset | — | Sí | No | — | — | — | — |
| NormalizedEmail | Correo normalizado. | nvarchar(256) | 256 | Sí | No | — | — | EmailIndex (NormalizedEmail) UNIQUE WHERE [NormalizedEmail] IS NOT NULL | — |
| NormalizedUserName | Nombre de usuario normalizado. | nvarchar(256) | 256 | Sí | No | — | — | UserNameIndex (NormalizedUserName) UNIQUE WHERE [NormalizedUserName] IS NOT NULL | — |
| PasswordHash | Hash de Identity; no se crean usuarios ni contraseñas en esta fase. | nvarchar(max) | max | Sí | No | — | — | — | — |
| PhoneNumber | Teléfono de Identity. | nvarchar(max) | max | Sí | No | — | — | — | — |
| PhoneNumberConfirmed | Confirmación del teléfono. | bit | — | No | No | — | — | — | — |
| SecurityStamp | Sello de seguridad de Identity. | nvarchar(max) | max | Sí | No | — | — | — | — |
| TwoFactorEnabled | Indicador de doble factor; sin flujo implementado. | bit | — | No | No | — | — | — | — |
| UserName | Nombre de usuario de Identity. | nvarchar(256) | 256 | Sí | No | — | — | — | — |



## AuditLogs

Entidad: AuditLog.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| ActorUserId | Responsable del evento; NULL si es del sistema. | uniqueidentifier | — | Sí | No | FK_AuditLogs_AspNetUsers_ActorUserId → AspNetUsers(Id) | — | IX_AuditLogs_ActorUserId (ActorUserId) | — |
| Description | Descripción o resumen del registro. | nvarchar(2000) | 2000 | No | No | — | CK_AuditLogs_Description: LEN(LTRIM(RTRIM([Description]))) > 0 | — | — |
| EntityId | Identificador auditado; referencia polimórfica sin FK. | uniqueidentifier | — | No | No | — | — | IX_AuditLogs_EntityType_EntityId_OccurredAt (EntityType, EntityId, OccurredAt) | — |
| EntityType | Tipo técnico auditado; referencia descriptiva. | nvarchar(100) | 100 | No | No | — | CK_AuditLogs_EntityType: LEN(LTRIM(RTRIM([EntityType]))) > 0 | IX_AuditLogs_EntityType_EntityId_OccurredAt (EntityType, EntityId, OccurredAt) | — |
| EventType | Nombre técnico del evento de auditoría. | nvarchar(100) | 100 | No | No | — | CK_AuditLogs_EventType: LEN(LTRIM(RTRIM([EventType]))) > 0 | — | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_AuditLogs (Id) PK | — |
| OccurredAt | Instante UTC del movimiento o evento. | datetimeoffset | — | No | No | — | — | IX_AuditLogs_OccurredAt (OccurredAt); IX_AuditLogs_EntityType_EntityId_OccurredAt (EntityType, EntityId, OccurredAt) | SYSUTCDATETIME() |

- FK FK_AuditLogs_AspNetUsers_ActorUserId: (ActorUserId) → AspNetUsers; ON DELETE NO ACTION.


## Customers

Entidad: Customer.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| CreatedByUserId | Usuario creador; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_Customers_AspNetUsers_CreatedByUserId → AspNetUsers(Id) | — | IX_Customers_CreatedByUserId (CreatedByUserId) | — |
| Email | Correo electrónico. | nvarchar(254) | 254 | Sí | No | — | — | — | — |
| FirstName | Nombres de la persona. | nvarchar(100) | 100 | No | No | — | CK_Customers_FirstName: LEN(LTRIM(RTRIM([FirstName]))) > 0 | — | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_Customers (Id) PK | — |
| IsActive | Disponibilidad lógica; no elimina historial. | bit | — | No | No | — | — | — | 1 |
| LastName | Apellidos de la persona. | nvarchar(100) | 100 | No | No | — | CK_Customers_LastName: LEN(LTRIM(RTRIM([LastName]))) > 0 | — | — |
| Phone | Teléfono de contacto. | nvarchar(30) | 30 | No | No | — | CK_Customers_Phone: LEN(LTRIM(RTRIM([Phone]))) > 0 | — | — |
| UpdatedAt | Última actualización registrada por métodos del dominio. | datetimeoffset | — | Sí | No | — | CK_Customers_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | — | — |
| UpdatedByUserId | Usuario de última actualización; NULL si fue del sistema o no hubo cambios. | uniqueidentifier | — | Sí | No | FK_Customers_AspNetUsers_UpdatedByUserId → AspNetUsers(Id) | CK_Customers_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | IX_Customers_UpdatedByUserId (UpdatedByUserId) | — |

- FK FK_Customers_AspNetUsers_CreatedByUserId: (CreatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_Customers_AspNetUsers_UpdatedByUserId: (UpdatedByUserId) → AspNetUsers; ON DELETE NO ACTION.


## Drivers

Entidad: Driver.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| CreatedByUserId | Usuario creador; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_Drivers_AspNetUsers_CreatedByUserId → AspNetUsers(Id) | — | IX_Drivers_CreatedByUserId (CreatedByUserId) | — |
| FirstName | Nombres de la persona. | nvarchar(100) | 100 | No | No | — | CK_Drivers_FirstName: LEN(LTRIM(RTRIM([FirstName]))) > 0 | — | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_Drivers (Id) PK | — |
| IsActive | Disponibilidad lógica; no elimina historial. | bit | — | No | No | — | — | — | 1 |
| LastName | Apellidos de la persona. | nvarchar(100) | 100 | No | No | — | CK_Drivers_LastName: LEN(LTRIM(RTRIM([LastName]))) > 0 | — | — |
| LicenseNumber | Número de licencia del conductor propio. | nvarchar(50) | 50 | No | No | — | CK_Drivers_LicenseNumber: LEN(LTRIM(RTRIM([LicenseNumber]))) > 0 | — | — |
| Phone | Teléfono de contacto. | nvarchar(30) | 30 | No | No | — | CK_Drivers_Phone: LEN(LTRIM(RTRIM([Phone]))) > 0 | — | — |
| UpdatedAt | Última actualización registrada por métodos del dominio. | datetimeoffset | — | Sí | No | — | CK_Drivers_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | — | — |
| UpdatedByUserId | Usuario de última actualización; NULL si fue del sistema o no hubo cambios. | uniqueidentifier | — | Sí | No | FK_Drivers_AspNetUsers_UpdatedByUserId → AspNetUsers(Id) | CK_Drivers_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | IX_Drivers_UpdatedByUserId (UpdatedByUserId) | — |

- FK FK_Drivers_AspNetUsers_CreatedByUserId: (CreatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_Drivers_AspNetUsers_UpdatedByUserId: (UpdatedByUserId) → AspNetUsers; ON DELETE NO ACTION.


## ExpenseCategories

Entidad: ExpenseCategory.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| CreatedByUserId | Usuario creador; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_ExpenseCategories_AspNetUsers_CreatedByUserId → AspNetUsers(Id) | — | IX_ExpenseCategories_CreatedByUserId (CreatedByUserId) | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_ExpenseCategories (Id) PK | — |
| IsActive | Disponibilidad lógica; no elimina historial. | bit | — | No | No | — | — | — | 1 |
| Name | Nombre de categoría o rol de Identity, según tabla. | nvarchar(100) | 100 | No | No | — | CK_ExpenseCategories_Name: LEN(LTRIM(RTRIM([Name]))) > 0 | — | — |
| UpdatedAt | Última actualización registrada por métodos del dominio. | datetimeoffset | — | Sí | No | — | CK_ExpenseCategories_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | — | — |
| UpdatedByUserId | Usuario de última actualización; NULL si fue del sistema o no hubo cambios. | uniqueidentifier | — | Sí | No | FK_ExpenseCategories_AspNetUsers_UpdatedByUserId → AspNetUsers(Id) | CK_ExpenseCategories_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | IX_ExpenseCategories_UpdatedByUserId (UpdatedByUserId) | — |

- FK FK_ExpenseCategories_AspNetUsers_CreatedByUserId: (CreatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_ExpenseCategories_AspNetUsers_UpdatedByUserId: (UpdatedByUserId) → AspNetUsers; ON DELETE NO ACTION.


## ExpenseTransactions

Entidad: ExpenseTransaction.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| AccountPayableId | Cuenta por pagar del pago; FK compuesta con Currency. | uniqueidentifier | — | Sí | No | FK_ExpenseTransactions_AccountsPayable_AccountPayableId_Currency → AccountsPayable(Id, Currency) | CK_ExpenseTransactions_Association: [AccountPayableId] IS NULL OR [TransportServiceId] IS NULL | IX_ExpenseTransactions_AccountPayableId_Currency (AccountPayableId, Currency) | — |
| Amount | Importe original positivo; no representa un saldo. | decimal(18,2) | 18,2 | No | No | — | CK_ExpenseTransactions_Amount: [Amount] > 0 | — | — |
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| CreatedByUserId | Usuario creador; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_ExpenseTransactions_AspNetUsers_CreatedByUserId → AspNetUsers(Id) | — | IX_ExpenseTransactions_CreatedByUserId (CreatedByUserId) | — |
| Currency | DOP o USD, almacenada como texto con comparación binaria. | varchar(3) | 3 | No | No | FK_ExpenseTransactions_AccountsPayable_AccountPayableId_Currency → AccountsPayable(Id, Currency) | CK_ExpenseTransactions_Currency: [Currency] IN ('DOP', 'USD'); Collation Latin1_General_100_BIN2 | IX_ExpenseTransactions_AccountPayableId_Currency (AccountPayableId, Currency) | — |
| Description | Descripción o resumen del registro. | nvarchar(500) | 500 | No | No | — | CK_ExpenseTransactions_Description: LEN(LTRIM(RTRIM([Description]))) > 0 | — | — |
| ExpenseCategoryId | Categoría obligatoria del gasto. | uniqueidentifier | — | No | No | FK_ExpenseTransactions_ExpenseCategories_ExpenseCategoryId → ExpenseCategories(Id) | — | IX_ExpenseTransactions_ExpenseCategoryId (ExpenseCategoryId) | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_ExpenseTransactions (Id) PK | — |
| IsVoided | Anulación lógica que conserva importe e historial. | bit | — | No | No | — | CK_ExpenseTransactions_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | 0 |
| OccurredAt | Instante UTC del movimiento o evento. | datetimeoffset | — | No | No | — | — | IX_ExpenseTransactions_OccurredAt (OccurredAt) | — |
| PaymentMethod | Cash, BankTransfer, Card u Other; catálogo provisional. | varchar(24) | 24 | No | No | — | CK_ExpenseTransactions_PaymentMethod: [PaymentMethod] IN ('Cash', 'BankTransfer', 'Card', 'Other'); Collation Latin1_General_100_BIN2 | — | — |
| RowVersion | Token de concurrencia generado por SQL Server; no es una fecha. | rowversion | — | No | No | — | Token de concurrencia | — | — |
| TransportServiceId | Servicio asociado; en movimientos es vínculo directo exclusivo sin cuenta. | uniqueidentifier | — | Sí | No | FK_ExpenseTransactions_TransportServices_TransportServiceId → TransportServices(Id) | CK_ExpenseTransactions_Association: [AccountPayableId] IS NULL OR [TransportServiceId] IS NULL | IX_ExpenseTransactions_TransportServiceId (TransportServiceId) | — |
| UpdatedAt | Última actualización registrada por métodos del dominio. | datetimeoffset | — | Sí | No | — | CK_ExpenseTransactions_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | — | — |
| UpdatedByUserId | Usuario de última actualización; NULL si fue del sistema o no hubo cambios. | uniqueidentifier | — | Sí | No | FK_ExpenseTransactions_AspNetUsers_UpdatedByUserId → AspNetUsers(Id) | CK_ExpenseTransactions_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | IX_ExpenseTransactions_UpdatedByUserId (UpdatedByUserId) | — |
| VoidReason | Motivo obligatorio al anular. | nvarchar(500) | 500 | Sí | No | — | CK_ExpenseTransactions_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | — |
| VoidedAt | Instante UTC de anulación. | datetimeoffset | — | Sí | No | — | CK_ExpenseTransactions_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | — |
| VoidedByUserId | Usuario que anula; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_ExpenseTransactions_AspNetUsers_VoidedByUserId → AspNetUsers(Id) | CK_ExpenseTransactions_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | IX_ExpenseTransactions_VoidedByUserId (VoidedByUserId) | — |

- FK FK_ExpenseTransactions_AspNetUsers_CreatedByUserId: (CreatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_ExpenseTransactions_ExpenseCategories_ExpenseCategoryId: (ExpenseCategoryId) → ExpenseCategories; ON DELETE NO ACTION.
- FK FK_ExpenseTransactions_TransportServices_TransportServiceId: (TransportServiceId) → TransportServices; ON DELETE NO ACTION.
- FK FK_ExpenseTransactions_AspNetUsers_UpdatedByUserId: (UpdatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_ExpenseTransactions_AspNetUsers_VoidedByUserId: (VoidedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_ExpenseTransactions_AccountsPayable_AccountPayableId_Currency: (AccountPayableId, Currency) → AccountsPayable; ON DELETE NO ACTION.


## IncomeTransactions

Entidad: IncomeTransaction.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| AccountReceivableId | Cuenta por cobrar del abono; FK compuesta con Currency. | uniqueidentifier | — | Sí | No | FK_IncomeTransactions_AccountsReceivable_AccountReceivableId_Currency → AccountsReceivable(Id, Currency) | CK_IncomeTransactions_Association: [AccountReceivableId] IS NULL OR [TransportServiceId] IS NULL | IX_IncomeTransactions_AccountReceivableId_Currency (AccountReceivableId, Currency) | — |
| Amount | Importe original positivo; no representa un saldo. | decimal(18,2) | 18,2 | No | No | — | CK_IncomeTransactions_Amount: [Amount] > 0 | — | — |
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| CreatedByUserId | Usuario creador; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_IncomeTransactions_AspNetUsers_CreatedByUserId → AspNetUsers(Id) | — | IX_IncomeTransactions_CreatedByUserId (CreatedByUserId) | — |
| Currency | DOP o USD, almacenada como texto con comparación binaria. | varchar(3) | 3 | No | No | FK_IncomeTransactions_AccountsReceivable_AccountReceivableId_Currency → AccountsReceivable(Id, Currency) | CK_IncomeTransactions_Currency: [Currency] IN ('DOP', 'USD'); Collation Latin1_General_100_BIN2 | IX_IncomeTransactions_AccountReceivableId_Currency (AccountReceivableId, Currency) | — |
| Description | Descripción o resumen del registro. | nvarchar(500) | 500 | No | No | — | CK_IncomeTransactions_Description: LEN(LTRIM(RTRIM([Description]))) > 0 | — | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_IncomeTransactions (Id) PK | — |
| IsVoided | Anulación lógica que conserva importe e historial. | bit | — | No | No | — | CK_IncomeTransactions_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | 0 |
| OccurredAt | Instante UTC del movimiento o evento. | datetimeoffset | — | No | No | — | — | IX_IncomeTransactions_OccurredAt (OccurredAt) | — |
| PaymentMethod | Cash, BankTransfer, Card u Other; catálogo provisional. | varchar(24) | 24 | No | No | — | CK_IncomeTransactions_PaymentMethod: [PaymentMethod] IN ('Cash', 'BankTransfer', 'Card', 'Other'); Collation Latin1_General_100_BIN2 | — | — |
| RowVersion | Token de concurrencia generado por SQL Server; no es una fecha. | rowversion | — | No | No | — | Token de concurrencia | — | — |
| TransportServiceId | Servicio asociado; en movimientos es vínculo directo exclusivo sin cuenta. | uniqueidentifier | — | Sí | No | FK_IncomeTransactions_TransportServices_TransportServiceId → TransportServices(Id) | CK_IncomeTransactions_Association: [AccountReceivableId] IS NULL OR [TransportServiceId] IS NULL | IX_IncomeTransactions_TransportServiceId (TransportServiceId) | — |
| UpdatedAt | Última actualización registrada por métodos del dominio. | datetimeoffset | — | Sí | No | — | CK_IncomeTransactions_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | — | — |
| UpdatedByUserId | Usuario de última actualización; NULL si fue del sistema o no hubo cambios. | uniqueidentifier | — | Sí | No | FK_IncomeTransactions_AspNetUsers_UpdatedByUserId → AspNetUsers(Id) | CK_IncomeTransactions_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | IX_IncomeTransactions_UpdatedByUserId (UpdatedByUserId) | — |
| VoidReason | Motivo obligatorio al anular. | nvarchar(500) | 500 | Sí | No | — | CK_IncomeTransactions_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | — |
| VoidedAt | Instante UTC de anulación. | datetimeoffset | — | Sí | No | — | CK_IncomeTransactions_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | — | — |
| VoidedByUserId | Usuario que anula; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_IncomeTransactions_AspNetUsers_VoidedByUserId → AspNetUsers(Id) | CK_IncomeTransactions_Void: ([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0) | IX_IncomeTransactions_VoidedByUserId (VoidedByUserId) | — |

- FK FK_IncomeTransactions_AspNetUsers_CreatedByUserId: (CreatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_IncomeTransactions_TransportServices_TransportServiceId: (TransportServiceId) → TransportServices; ON DELETE NO ACTION.
- FK FK_IncomeTransactions_AspNetUsers_UpdatedByUserId: (UpdatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_IncomeTransactions_AspNetUsers_VoidedByUserId: (VoidedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_IncomeTransactions_AccountsReceivable_AccountReceivableId_Currency: (AccountReceivableId, Currency) → AccountsReceivable; ON DELETE NO ACTION.


## ServiceLegs

Entidad: ServiceLeg.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| ArrivalAt | Llegada UTC, posterior a la salida. | datetimeoffset | — | No | No | — | CK_ServiceLegs_Schedule: [ArrivalAt] > [DepartureAt] | IX_ServiceLegs_DriverId_DepartureAt_ArrivalAt (DriverId, DepartureAt, ArrivalAt); IX_ServiceLegs_VehicleId_DepartureAt_ArrivalAt (VehicleId, DepartureAt, ArrivalAt) | — |
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| CreatedByUserId | Usuario creador; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_ServiceLegs_AspNetUsers_CreatedByUserId → AspNetUsers(Id) | — | IX_ServiceLegs_CreatedByUserId (CreatedByUserId) | — |
| DepartureAt | Salida programada UTC. | datetimeoffset | — | No | No | — | CK_ServiceLegs_Schedule: [ArrivalAt] > [DepartureAt] | IX_ServiceLegs_DriverId_DepartureAt_ArrivalAt (DriverId, DepartureAt, ArrivalAt); IX_ServiceLegs_VehicleId_DepartureAt_ArrivalAt (VehicleId, DepartureAt, ArrivalAt) | — |
| Destination | Destino del trayecto. | nvarchar(200) | 200 | No | No | — | CK_ServiceLegs_Destination: LEN(LTRIM(RTRIM([Destination]))) > 0 | — | — |
| DriverId | Conductor propio asignado; puede quedar pendiente. | uniqueidentifier | — | Sí | No | FK_ServiceLegs_Drivers_DriverId → Drivers(Id) | CK_ServiceLegs_ConfirmedAssignment: [Status] NOT IN ('Confirmed', 'InProgress', 'Completed') OR ([DriverId] IS NOT NULL AND [VehicleId] IS NOT NULL) | IX_ServiceLegs_DriverId_DepartureAt_ArrivalAt (DriverId, DepartureAt, ArrivalAt) | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_ServiceLegs (Id) PK | — |
| LegType | Outbound o Return, único por servicio. | varchar(24) | 24 | No | No | — | CK_ServiceLegs_LegType: [LegType] IN ('Outbound', 'Return'); Collation Latin1_General_100_BIN2 | IX_ServiceLegs_TransportServiceId_LegType (TransportServiceId, LegType) UNIQUE | — |
| Origin | Origen del trayecto. | nvarchar(200) | 200 | No | No | — | CK_ServiceLegs_Origin: LEN(LTRIM(RTRIM([Origin]))) > 0 | — | — |
| Status | Pending, Confirmed, InProgress, Completed o Cancelled. | varchar(24) | 24 | No | No | — | CK_ServiceLegs_ConfirmedAssignment: [Status] NOT IN ('Confirmed', 'InProgress', 'Completed') OR ([DriverId] IS NOT NULL AND [VehicleId] IS NOT NULL); CK_ServiceLegs_Status: [Status] IN ('Pending', 'Confirmed', 'InProgress', 'Completed', 'Cancelled'); Collation Latin1_General_100_BIN2 | — | — |
| TransportServiceId | Servicio asociado; en movimientos es vínculo directo exclusivo sin cuenta. | uniqueidentifier | — | No | No | FK_ServiceLegs_TransportServices_TransportServiceId → TransportServices(Id) | — | IX_ServiceLegs_TransportServiceId_LegType (TransportServiceId, LegType) UNIQUE | — |
| UpdatedAt | Última actualización registrada por métodos del dominio. | datetimeoffset | — | Sí | No | — | CK_ServiceLegs_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | — | — |
| UpdatedByUserId | Usuario de última actualización; NULL si fue del sistema o no hubo cambios. | uniqueidentifier | — | Sí | No | FK_ServiceLegs_AspNetUsers_UpdatedByUserId → AspNetUsers(Id) | CK_ServiceLegs_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | IX_ServiceLegs_UpdatedByUserId (UpdatedByUserId) | — |
| VehicleId | Vehículo propio asignado; puede quedar pendiente. | uniqueidentifier | — | Sí | No | FK_ServiceLegs_Vehicles_VehicleId → Vehicles(Id) | CK_ServiceLegs_ConfirmedAssignment: [Status] NOT IN ('Confirmed', 'InProgress', 'Completed') OR ([DriverId] IS NOT NULL AND [VehicleId] IS NOT NULL) | IX_ServiceLegs_VehicleId_DepartureAt_ArrivalAt (VehicleId, DepartureAt, ArrivalAt) | — |

- FK FK_ServiceLegs_AspNetUsers_CreatedByUserId: (CreatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_ServiceLegs_Drivers_DriverId: (DriverId) → Drivers; ON DELETE NO ACTION.
- FK FK_ServiceLegs_TransportServices_TransportServiceId: (TransportServiceId) → TransportServices; ON DELETE NO ACTION.
- FK FK_ServiceLegs_AspNetUsers_UpdatedByUserId: (UpdatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_ServiceLegs_Vehicles_VehicleId: (VehicleId) → Vehicles; ON DELETE NO ACTION.


## TransportServices

Entidad: TransportService.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| AgreedAmount | Precio total acordado para el servicio completo. | decimal(18,2) | 18,2 | No | No | — | CK_TransportServices_Amount: [AgreedAmount] > 0 | — | — |
| Code | Código del servicio, normalizado en mayúsculas por el dominio. | nvarchar(30) | 30 | No | No | — | CK_TransportServices_Code: LEN(LTRIM(RTRIM([Code]))) > 0 | IX_TransportServices_Code (Code) UNIQUE | — |
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| CreatedByUserId | Usuario creador; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_TransportServices_AspNetUsers_CreatedByUserId → AspNetUsers(Id) | — | IX_TransportServices_CreatedByUserId (CreatedByUserId) | — |
| Currency | DOP o USD, almacenada como texto con comparación binaria. | varchar(3) | 3 | No | No | — | CK_TransportServices_Currency: [Currency] IN ('DOP', 'USD'); Collation Latin1_General_100_BIN2 | — | — |
| CustomerId | Cliente particular que solicita el servicio. | uniqueidentifier | — | No | No | FK_TransportServices_Customers_CustomerId → Customers(Id) | — | IX_TransportServices_CustomerId (CustomerId) | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_TransportServices (Id) PK | — |
| PassengerCount | Cantidad positiva de pasajeros. | int | — | No | No | — | CK_TransportServices_Passengers: [PassengerCount] > 0 | — | — |
| RowVersion | Token de concurrencia generado por SQL Server; no es una fecha. | rowversion | — | No | No | — | Token de concurrencia | — | — |
| Status | Pending, Confirmed, InProgress, Completed o Cancelled. | varchar(24) | 24 | No | No | — | CK_TransportServices_Status: [Status] IN ('Pending', 'Confirmed', 'InProgress', 'Completed', 'Cancelled'); Collation Latin1_General_100_BIN2 | — | — |
| TripType | OneWay o RoundTrip; viaje redondo como un único servicio. | varchar(24) | 24 | No | No | — | CK_TransportServices_TripType: [TripType] IN ('OneWay', 'RoundTrip'); Collation Latin1_General_100_BIN2 | — | — |
| UpdatedAt | Última actualización registrada por métodos del dominio. | datetimeoffset | — | Sí | No | — | CK_TransportServices_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | — | — |
| UpdatedByUserId | Usuario de última actualización; NULL si fue del sistema o no hubo cambios. | uniqueidentifier | — | Sí | No | FK_TransportServices_AspNetUsers_UpdatedByUserId → AspNetUsers(Id) | CK_TransportServices_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | IX_TransportServices_UpdatedByUserId (UpdatedByUserId) | — |

- FK FK_TransportServices_AspNetUsers_CreatedByUserId: (CreatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_TransportServices_Customers_CustomerId: (CustomerId) → Customers; ON DELETE NO ACTION.
- FK FK_TransportServices_AspNetUsers_UpdatedByUserId: (UpdatedByUserId) → AspNetUsers; ON DELETE NO ACTION.


## Vehicles

Entidad: Vehicle.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| Capacity | Capacidad positiva de pasajeros. | int | — | No | No | — | CK_Vehicles_Capacity: [Capacity] > 0 | — | — |
| CreatedAt | Fecha UTC de creación, también inicializada en C#. | datetimeoffset | — | No | No | — | — | — | SYSUTCDATETIME() |
| CreatedByUserId | Usuario creador; NULL permite operaciones del sistema. | uniqueidentifier | — | Sí | No | FK_Vehicles_AspNetUsers_CreatedByUserId → AspNetUsers(Id) | — | IX_Vehicles_CreatedByUserId (CreatedByUserId) | — |
| Description | Descripción o resumen del registro. | nvarchar(200) | 200 | No | No | — | CK_Vehicles_Description: LEN(LTRIM(RTRIM([Description]))) > 0 | — | — |
| Id | Identificador del registro. | uniqueidentifier | — | No | Sí | — | — | PK_Vehicles (Id) PK | — |
| IsActive | Disponibilidad lógica; no elimina historial. | bit | — | No | No | — | — | — | 1 |
| LicensePlate | Placa del vehículo propio, normalizada en mayúsculas por el dominio. | nvarchar(20) | 20 | No | No | — | CK_Vehicles_LicensePlate: LEN(LTRIM(RTRIM([LicensePlate]))) > 0 | IX_Vehicles_LicensePlate (LicensePlate) UNIQUE | — |
| UpdatedAt | Última actualización registrada por métodos del dominio. | datetimeoffset | — | Sí | No | — | CK_Vehicles_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | — | — |
| UpdatedByUserId | Usuario de última actualización; NULL si fue del sistema o no hubo cambios. | uniqueidentifier | — | Sí | No | FK_Vehicles_AspNetUsers_UpdatedByUserId → AspNetUsers(Id) | CK_Vehicles_UpdateAudit: ([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL | IX_Vehicles_UpdatedByUserId (UpdatedByUserId) | — |

- FK FK_Vehicles_AspNetUsers_CreatedByUserId: (CreatedByUserId) → AspNetUsers; ON DELETE NO ACTION.
- FK FK_Vehicles_AspNetUsers_UpdatedByUserId: (UpdatedByUserId) → AspNetUsers; ON DELETE NO ACTION.

## __EFMigrationsHistory

Tabla técnica creada por EF Core al aplicar migraciones; no es entidad de dominio ni de Identity.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| MigrationId | Identificador de migración aplicada | nvarchar(150) | 150 | No | Sí | — | PK___EFMigrationsHistory | PK | — |
| ProductVersion | Versión de EF Core | nvarchar(32) | 32 | No | No | — | — | — | — |
