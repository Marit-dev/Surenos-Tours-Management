using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurenosTours.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialDomainModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EventType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.CheckConstraint("CK_AuditLogs_Description", "LEN(LTRIM(RTRIM([Description]))) > 0");
                    table.CheckConstraint("CK_AuditLogs_EntityType", "LEN(LTRIM(RTRIM([EntityType]))) > 0");
                    table.CheckConstraint("CK_AuditLogs_EventType", "LEN(LTRIM(RTRIM([EventType]))) > 0");
                    table.ForeignKey(
                        name: "FK_AuditLogs_AspNetUsers_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                    table.CheckConstraint("CK_Customers_FirstName", "LEN(LTRIM(RTRIM([FirstName]))) > 0");
                    table.CheckConstraint("CK_Customers_LastName", "LEN(LTRIM(RTRIM([LastName]))) > 0");
                    table.CheckConstraint("CK_Customers_Phone", "LEN(LTRIM(RTRIM([Phone]))) > 0");
                    table.CheckConstraint("CK_Customers_UpdateAudit", "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_Customers_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Customers_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Drivers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LicenseNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Drivers", x => x.Id);
                    table.CheckConstraint("CK_Drivers_FirstName", "LEN(LTRIM(RTRIM([FirstName]))) > 0");
                    table.CheckConstraint("CK_Drivers_LastName", "LEN(LTRIM(RTRIM([LastName]))) > 0");
                    table.CheckConstraint("CK_Drivers_LicenseNumber", "LEN(LTRIM(RTRIM([LicenseNumber]))) > 0");
                    table.CheckConstraint("CK_Drivers_Phone", "LEN(LTRIM(RTRIM([Phone]))) > 0");
                    table.CheckConstraint("CK_Drivers_UpdateAudit", "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_Drivers_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Drivers_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExpenseCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseCategories", x => x.Id);
                    table.CheckConstraint("CK_ExpenseCategories_Name", "LEN(LTRIM(RTRIM([Name]))) > 0");
                    table.CheckConstraint("CK_ExpenseCategories_UpdateAudit", "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ExpenseCategories_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExpenseCategories_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Vehicles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LicensePlate = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vehicles", x => x.Id);
                    table.CheckConstraint("CK_Vehicles_Capacity", "[Capacity] > 0");
                    table.CheckConstraint("CK_Vehicles_Description", "LEN(LTRIM(RTRIM([Description]))) > 0");
                    table.CheckConstraint("CK_Vehicles_LicensePlate", "LEN(LTRIM(RTRIM([LicensePlate]))) > 0");
                    table.CheckConstraint("CK_Vehicles_UpdateAudit", "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_Vehicles_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Vehicles_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TransportServices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TripType = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Status = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false, collation: "Latin1_General_100_BIN2"),
                    PassengerCount = table.Column<int>(type: "int", nullable: false),
                    AgreedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false, collation: "Latin1_General_100_BIN2"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransportServices", x => x.Id);
                    table.CheckConstraint("CK_TransportServices_Amount", "[AgreedAmount] > 0");
                    table.CheckConstraint("CK_TransportServices_Code", "LEN(LTRIM(RTRIM([Code]))) > 0");
                    table.CheckConstraint("CK_TransportServices_Currency", "[Currency] IN ('DOP', 'USD')");
                    table.CheckConstraint("CK_TransportServices_Passengers", "[PassengerCount] > 0");
                    table.CheckConstraint("CK_TransportServices_Status", "[Status] IN ('Pending', 'Confirmed', 'InProgress', 'Completed', 'Cancelled')");
                    table.CheckConstraint("CK_TransportServices_TripType", "[TripType] IN ('OneWay', 'RoundTrip')");
                    table.CheckConstraint("CK_TransportServices_UpdateAudit", "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_TransportServices_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TransportServices_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TransportServices_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AccountsPayable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreditorName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TransportServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false, collation: "Latin1_General_100_BIN2"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    IsVoided = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    VoidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    VoidedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountsPayable", x => x.Id);
                    table.UniqueConstraint("AK_AccountsPayable_Id_Currency", x => new { x.Id, x.Currency });
                    table.CheckConstraint("CK_AccountsPayable_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_AccountsPayable_CreditorName", "LEN(LTRIM(RTRIM([CreditorName]))) > 0");
                    table.CheckConstraint("CK_AccountsPayable_Currency", "[Currency] IN ('DOP', 'USD')");
                    table.CheckConstraint("CK_AccountsPayable_Description", "LEN(LTRIM(RTRIM([Description]))) > 0");
                    table.CheckConstraint("CK_AccountsPayable_UpdateAudit", "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL");
                    table.CheckConstraint("CK_AccountsPayable_Void", "([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)");
                    table.ForeignKey(
                        name: "FK_AccountsPayable_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AccountsPayable_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AccountsPayable_AspNetUsers_VoidedByUserId",
                        column: x => x.VoidedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AccountsPayable_TransportServices_TransportServiceId",
                        column: x => x.TransportServiceId,
                        principalTable: "TransportServices",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AccountsReceivable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransportServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false, collation: "Latin1_General_100_BIN2"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    IsVoided = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    VoidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    VoidedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountsReceivable", x => x.Id);
                    table.UniqueConstraint("AK_AccountsReceivable_Id_Currency", x => new { x.Id, x.Currency });
                    table.CheckConstraint("CK_AccountsReceivable_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_AccountsReceivable_Currency", "[Currency] IN ('DOP', 'USD')");
                    table.CheckConstraint("CK_AccountsReceivable_UpdateAudit", "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL");
                    table.CheckConstraint("CK_AccountsReceivable_Void", "([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)");
                    table.ForeignKey(
                        name: "FK_AccountsReceivable_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AccountsReceivable_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AccountsReceivable_AspNetUsers_VoidedByUserId",
                        column: x => x.VoidedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AccountsReceivable_TransportServices_TransportServiceId",
                        column: x => x.TransportServiceId,
                        principalTable: "TransportServices",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ServiceLegs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransportServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LegType = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Origin = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Destination = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DepartureAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ArrivalAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DriverId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false, collation: "Latin1_General_100_BIN2"),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceLegs", x => x.Id);
                    table.CheckConstraint("CK_ServiceLegs_ConfirmedAssignment", "[Status] NOT IN ('Confirmed', 'InProgress', 'Completed') OR ([DriverId] IS NOT NULL AND [VehicleId] IS NOT NULL)");
                    table.CheckConstraint("CK_ServiceLegs_Destination", "LEN(LTRIM(RTRIM([Destination]))) > 0");
                    table.CheckConstraint("CK_ServiceLegs_LegType", "[LegType] IN ('Outbound', 'Return')");
                    table.CheckConstraint("CK_ServiceLegs_Origin", "LEN(LTRIM(RTRIM([Origin]))) > 0");
                    table.CheckConstraint("CK_ServiceLegs_Schedule", "[ArrivalAt] > [DepartureAt]");
                    table.CheckConstraint("CK_ServiceLegs_Status", "[Status] IN ('Pending', 'Confirmed', 'InProgress', 'Completed', 'Cancelled')");
                    table.CheckConstraint("CK_ServiceLegs_UpdateAudit", "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ServiceLegs_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ServiceLegs_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ServiceLegs_Drivers_DriverId",
                        column: x => x.DriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ServiceLegs_TransportServices_TransportServiceId",
                        column: x => x.TransportServiceId,
                        principalTable: "TransportServices",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ServiceLegs_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExpenseTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountPayableId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TransportServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExpenseCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PaymentMethod = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false, collation: "Latin1_General_100_BIN2"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    IsVoided = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    VoidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    VoidedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseTransactions", x => x.Id);
                    table.CheckConstraint("CK_ExpenseTransactions_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_ExpenseTransactions_Association", "[AccountPayableId] IS NULL OR [TransportServiceId] IS NULL");
                    table.CheckConstraint("CK_ExpenseTransactions_Currency", "[Currency] IN ('DOP', 'USD')");
                    table.CheckConstraint("CK_ExpenseTransactions_Description", "LEN(LTRIM(RTRIM([Description]))) > 0");
                    table.CheckConstraint("CK_ExpenseTransactions_PaymentMethod", "[PaymentMethod] IN ('Cash', 'BankTransfer', 'Card', 'Other')");
                    table.CheckConstraint("CK_ExpenseTransactions_UpdateAudit", "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL");
                    table.CheckConstraint("CK_ExpenseTransactions_Void", "([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)");
                    table.ForeignKey(
                        name: "FK_ExpenseTransactions_AccountsPayable_AccountPayableId_Currency",
                        columns: x => new { x.AccountPayableId, x.Currency },
                        principalTable: "AccountsPayable",
                        principalColumns: new[] { "Id", "Currency" });
                    table.ForeignKey(
                        name: "FK_ExpenseTransactions_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExpenseTransactions_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExpenseTransactions_AspNetUsers_VoidedByUserId",
                        column: x => x.VoidedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExpenseTransactions_ExpenseCategories_ExpenseCategoryId",
                        column: x => x.ExpenseCategoryId,
                        principalTable: "ExpenseCategories",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExpenseTransactions_TransportServices_TransportServiceId",
                        column: x => x.TransportServiceId,
                        principalTable: "TransportServices",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IncomeTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountReceivableId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TransportServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PaymentMethod = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false, collation: "Latin1_General_100_BIN2"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    IsVoided = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    VoidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    VoidedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncomeTransactions", x => x.Id);
                    table.CheckConstraint("CK_IncomeTransactions_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_IncomeTransactions_Association", "[AccountReceivableId] IS NULL OR [TransportServiceId] IS NULL");
                    table.CheckConstraint("CK_IncomeTransactions_Currency", "[Currency] IN ('DOP', 'USD')");
                    table.CheckConstraint("CK_IncomeTransactions_Description", "LEN(LTRIM(RTRIM([Description]))) > 0");
                    table.CheckConstraint("CK_IncomeTransactions_PaymentMethod", "[PaymentMethod] IN ('Cash', 'BankTransfer', 'Card', 'Other')");
                    table.CheckConstraint("CK_IncomeTransactions_UpdateAudit", "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL");
                    table.CheckConstraint("CK_IncomeTransactions_Void", "([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)");
                    table.ForeignKey(
                        name: "FK_IncomeTransactions_AccountsReceivable_AccountReceivableId_Currency",
                        columns: x => new { x.AccountReceivableId, x.Currency },
                        principalTable: "AccountsReceivable",
                        principalColumns: new[] { "Id", "Currency" });
                    table.ForeignKey(
                        name: "FK_IncomeTransactions_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_IncomeTransactions_AspNetUsers_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_IncomeTransactions_AspNetUsers_VoidedByUserId",
                        column: x => x.VoidedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_IncomeTransactions_TransportServices_TransportServiceId",
                        column: x => x.TransportServiceId,
                        principalTable: "TransportServices",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountsPayable_CreatedByUserId",
                table: "AccountsPayable",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountsPayable_TransportServiceId",
                table: "AccountsPayable",
                column: "TransportServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountsPayable_UpdatedByUserId",
                table: "AccountsPayable",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountsPayable_VoidedByUserId",
                table: "AccountsPayable",
                column: "VoidedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountsReceivable_CreatedByUserId",
                table: "AccountsReceivable",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountsReceivable_TransportServiceId",
                table: "AccountsReceivable",
                column: "TransportServiceId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountsReceivable_UpdatedByUserId",
                table: "AccountsReceivable",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountsReceivable_VoidedByUserId",
                table: "AccountsReceivable",
                column: "VoidedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActorUserId",
                table: "AuditLogs",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityType_EntityId_OccurredAt",
                table: "AuditLogs",
                columns: new[] { "EntityType", "EntityId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_OccurredAt",
                table: "AuditLogs",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_CreatedByUserId",
                table: "Customers",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_UpdatedByUserId",
                table: "Customers",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Drivers_CreatedByUserId",
                table: "Drivers",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Drivers_UpdatedByUserId",
                table: "Drivers",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseCategories_CreatedByUserId",
                table: "ExpenseCategories",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseCategories_UpdatedByUserId",
                table: "ExpenseCategories",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseTransactions_AccountPayableId_Currency",
                table: "ExpenseTransactions",
                columns: new[] { "AccountPayableId", "Currency" });

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseTransactions_CreatedByUserId",
                table: "ExpenseTransactions",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseTransactions_ExpenseCategoryId",
                table: "ExpenseTransactions",
                column: "ExpenseCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseTransactions_OccurredAt",
                table: "ExpenseTransactions",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseTransactions_TransportServiceId",
                table: "ExpenseTransactions",
                column: "TransportServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseTransactions_UpdatedByUserId",
                table: "ExpenseTransactions",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseTransactions_VoidedByUserId",
                table: "ExpenseTransactions",
                column: "VoidedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_IncomeTransactions_AccountReceivableId_Currency",
                table: "IncomeTransactions",
                columns: new[] { "AccountReceivableId", "Currency" });

            migrationBuilder.CreateIndex(
                name: "IX_IncomeTransactions_CreatedByUserId",
                table: "IncomeTransactions",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_IncomeTransactions_OccurredAt",
                table: "IncomeTransactions",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_IncomeTransactions_TransportServiceId",
                table: "IncomeTransactions",
                column: "TransportServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_IncomeTransactions_UpdatedByUserId",
                table: "IncomeTransactions",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_IncomeTransactions_VoidedByUserId",
                table: "IncomeTransactions",
                column: "VoidedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceLegs_CreatedByUserId",
                table: "ServiceLegs",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceLegs_DriverId_DepartureAt_ArrivalAt",
                table: "ServiceLegs",
                columns: new[] { "DriverId", "DepartureAt", "ArrivalAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceLegs_TransportServiceId_LegType",
                table: "ServiceLegs",
                columns: new[] { "TransportServiceId", "LegType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceLegs_UpdatedByUserId",
                table: "ServiceLegs",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceLegs_VehicleId_DepartureAt_ArrivalAt",
                table: "ServiceLegs",
                columns: new[] { "VehicleId", "DepartureAt", "ArrivalAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TransportServices_Code",
                table: "TransportServices",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransportServices_CreatedByUserId",
                table: "TransportServices",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportServices_CustomerId",
                table: "TransportServices",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_TransportServices_UpdatedByUserId",
                table: "TransportServices",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_CreatedByUserId",
                table: "Vehicles",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_LicensePlate",
                table: "Vehicles",
                column: "LicensePlate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_UpdatedByUserId",
                table: "Vehicles",
                column: "UpdatedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "ExpenseTransactions");

            migrationBuilder.DropTable(
                name: "IncomeTransactions");

            migrationBuilder.DropTable(
                name: "ServiceLegs");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AccountsPayable");

            migrationBuilder.DropTable(
                name: "ExpenseCategories");

            migrationBuilder.DropTable(
                name: "AccountsReceivable");

            migrationBuilder.DropTable(
                name: "Drivers");

            migrationBuilder.DropTable(
                name: "Vehicles");

            migrationBuilder.DropTable(
                name: "TransportServices");

            migrationBuilder.DropTable(
                name: "Customers");

            migrationBuilder.DropTable(
                name: "AspNetUsers");
        }
    }
}
