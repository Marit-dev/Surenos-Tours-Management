using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SurenosTours.Infrastructure.Persistence;

if (args.Length != 1) throw new ArgumentException("Supply the destination docs/database directory.");
var destination = Path.GetFullPath(args[0]);
Directory.CreateDirectory(destination);

// Metadata only: this placeholder is never opened and contains no credentials.
using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseSqlServer("Server=localhost;Database=DocumentationOnly;Integrated Security=True;Encrypt=True").Options);
var model = context.GetService<IDesignTimeModel>().Model;
var entities = model.GetEntityTypes().OrderBy(x => x.GetTableName(), StringComparer.Ordinal).ToArray();
var descriptions = new Dictionary<string, string>
{
    ["Id"] = "Identificador del registro.",
    ["CreatedAt"] = "Fecha UTC de creación, también inicializada en C#.",
    ["CreatedByUserId"] = "Usuario creador; NULL permite operaciones del sistema.",
    ["UpdatedAt"] = "Última actualización registrada por métodos del dominio.",
    ["UpdatedByUserId"] = "Usuario de última actualización; NULL si fue del sistema o no hubo cambios.",
    ["FirstName"] = "Nombres de la persona.",
    ["LastName"] = "Apellidos de la persona.",
    ["Phone"] = "Teléfono de contacto.",
    ["Email"] = "Correo electrónico.",
    ["IsActive"] = "Disponibilidad lógica; no elimina historial.",
    ["LicenseNumber"] = "Número de licencia del conductor propio.",
    ["LicensePlate"] = "Placa del vehículo propio, normalizada en mayúsculas por el dominio.",
    ["Capacity"] = "Capacidad positiva de pasajeros.",
    ["Code"] = "Código del servicio, normalizado en mayúsculas por el dominio.",
    ["CustomerId"] = "Cliente particular que solicita el servicio.",
    ["TripType"] = "OneWay o RoundTrip; viaje redondo como un único servicio.",
    ["Status"] = "Pending, Confirmed, InProgress, Completed o Cancelled.",
    ["PassengerCount"] = "Cantidad positiva de pasajeros.",
    ["AgreedAmount"] = "Precio total acordado para el servicio completo.",
    ["Currency"] = "DOP o USD, almacenada como texto con comparación binaria.",
    ["RowVersion"] = "Token de concurrencia generado por SQL Server; no es una fecha.",
    ["TransportServiceId"] = "Servicio asociado; en movimientos es vínculo directo exclusivo sin cuenta.",
    ["LegType"] = "Outbound o Return, único por servicio.",
    ["Origin"] = "Origen del trayecto.",
    ["Destination"] = "Destino del trayecto.",
    ["DepartureAt"] = "Salida programada UTC.",
    ["ArrivalAt"] = "Llegada UTC, posterior a la salida.",
    ["DriverId"] = "Conductor propio asignado; puede quedar pendiente.",
    ["VehicleId"] = "Vehículo propio asignado; puede quedar pendiente.",
    ["Amount"] = "Importe original positivo; no representa un saldo.",
    ["DueDate"] = "Fecha de vencimiento opcional, sin zona horaria.",
    ["IsVoided"] = "Anulación lógica que conserva importe e historial.",
    ["VoidedAt"] = "Instante UTC de anulación.",
    ["VoidedByUserId"] = "Usuario que anula; NULL permite operaciones del sistema.",
    ["VoidReason"] = "Motivo obligatorio al anular.",
    ["CreditorName"] = "Nombre del acreedor; sin catálogo especializado de proveedores.",
    ["Description"] = "Descripción o resumen del registro.",
    ["AccountReceivableId"] = "Cuenta por cobrar del abono; FK compuesta con Currency.",
    ["AccountPayableId"] = "Cuenta por pagar del pago; FK compuesta con Currency.",
    ["ExpenseCategoryId"] = "Categoría obligatoria del gasto.",
    ["OccurredAt"] = "Instante UTC del movimiento o evento.",
    ["PaymentMethod"] = "Cash, BankTransfer, Card u Other; catálogo provisional.",
    ["Name"] = "Nombre de categoría o rol de Identity, según tabla.",
    ["ActorUserId"] = "Responsable del evento; NULL si es del sistema.",
    ["EventType"] = "Nombre técnico del evento de auditoría.",
    ["EntityType"] = "Tipo técnico auditado; referencia descriptiva.",
    ["EntityId"] = "Identificador auditado; referencia polimórfica sin FK.",
    ["DisplayName"] = "Nombre visible del usuario administrativo.",
    ["UserName"] = "Nombre de usuario de Identity.",
    ["NormalizedUserName"] = "Nombre de usuario normalizado.",
    ["NormalizedName"] = "Nombre de rol normalizado.",
    ["NormalizedEmail"] = "Correo normalizado.",
    ["EmailConfirmed"] = "Confirmación de correo de Identity.",
    ["PasswordHash"] = "Hash de Identity; no se crean usuarios ni contraseñas en esta fase.",
    ["SecurityStamp"] = "Sello de seguridad de Identity.",
    ["ConcurrencyStamp"] = "Token de concurrencia de Identity.",
    ["PhoneNumber"] = "Teléfono de Identity.",
    ["PhoneNumberConfirmed"] = "Confirmación del teléfono.",
    ["TwoFactorEnabled"] = "Indicador de doble factor; sin flujo implementado.",
    ["LockoutEnd"] = "Fin del bloqueo de Identity.",
    ["LockoutEnabled"] = "Habilita bloqueo de Identity.",
    ["AccessFailedCount"] = "Intentos fallidos de Identity.",
    ["UserId"] = "Usuario de Identity.",
    ["RoleId"] = "Rol de Identity.",
    ["ClaimType"] = "Tipo de claim de Identity.",
    ["ClaimValue"] = "Valor del claim.",
    ["LoginProvider"] = "Proveedor de acceso externo.",
    ["ProviderKey"] = "Clave del proveedor externo.",
    ["ProviderDisplayName"] = "Nombre visible del proveedor.",
    ["Value"] = "Valor de token de Identity; sin datos sembrados."
};
string Escape(string text) => text.Replace("|", "&#124;").Replace("\r", "").Replace("\n", " ");
string Literal(object? value) => value is null ? "NULL" : value is bool flag ? (flag ? "1" : "0") :
    Convert.ToString(value, CultureInfo.InvariantCulture) ?? "NULL";
var dictionary = new StringBuilder("""
# Diccionario de datos

Generado desde el modelo de diseño real de ApplicationDbContext mediante database/tools/ModelDocumentation. Incluye 11 tablas de dominio y 7 de Identity. __EFMigrationsHistory se detalla al final.

Guid de dominio se asigna en C#, sin NEWID() predeterminado SQL. Fechas UTC se inicializan en C# y tienen respaldo SQL donde se indica. Enumeraciones almacenadas como texto. No hay columnas de saldo. Reglas transaccionales pendientes en business-rules.md.

""");
var er = new StringBuilder("""
# Modelo entidad-relación

Generado desde las FK efectivamente configuradas en ApplicationDbContext. EntityType/EntityId de AuditLog son referencias descriptivas, sin FK.

En movimientos, TransportServiceId es un vínculo directo exclusivo sin cuenta. Con cuenta, el servicio se obtiene a través de AccountsReceivable o AccountsPayable. No duplicar ambos caminos ni contar dos veces un movimiento. Las FK compuestas a cuentas incluyen Currency.

""");
var migrations = string.Join(", ", context.Database.GetMigrations());
dictionary.AppendLine().AppendLine($"Migraciones incluidas en el modelo: {migrations}.").AppendLine();
dictionary.AppendLine("UniqueUserEmail convierte EmailIndex en UNIQUE sobre AspNetUsers.NormalizedEmail, filtrado por IS NOT NULL. La unicidad corresponde al correo normalizado de Identity, no a Email sin normalizar. El filtro permite múltiples NULL para compatibilidad con el esquema original; las altas mediante la API exigen correo válido y único.").AppendLine();
// UK in the ER diagram marks a unique single-column index, including filtered indexes.
er.AppendLine().AppendLine($"Migraciones incluidas: {migrations}. UniqueUserEmail no agrega entidades ni FK; marca NormalizedEmail como UK por EmailIndex UNIQUE filtrado (IS NOT NULL). Los campos NULL no quedan sujetos a esa unicidad.").AppendLine();
er.AppendLine(new string((char)96, 3) + "mermaid").AppendLine("erDiagram");
foreach (var entity in entities)
{
    var table = entity.GetTableName()!;
    var store = StoreObjectIdentifier.Table(table, entity.GetSchema());
    var keys = entity.GetKeys().ToArray();
    var foreignKeys = entity.GetForeignKeys().ToArray();
    var checks = entity.GetCheckConstraints().ToArray();
    dictionary.AppendLine().AppendLine($"## {table}").AppendLine();
    dictionary.AppendLine($"Entidad: {entity.ClrType.Name}.").AppendLine();
    dictionary.AppendLine("| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |");
    dictionary.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
    er.AppendLine($"    {table} {{");
    foreach (var property in entity.GetProperties().OrderBy(x => x.Name, StringComparer.Ordinal))
    {
        var column = property.GetColumnName(store)!;
        var primary = entity.FindPrimaryKey()?.Properties.Contains(property) == true;
        var fks = foreignKeys.Where(x => x.Properties.Contains(property)).ToArray();
        var fkText = string.Join("; ", fks.Select(x =>
            $"{x.GetConstraintName()} → {x.PrincipalEntityType.GetTableName()}({string.Join(", ", x.PrincipalKey.Properties.Select(p => p.Name))})"));
        var restrictions = checks.Where(x => x.Sql.Contains($"[{column}]", StringComparison.Ordinal))
            .Select(x => $"{x.Name}: {x.Sql}").ToList();
        restrictions.AddRange(keys.Where(x => x != entity.FindPrimaryKey() && x.Properties.Contains(property))
            .Select(x => $"AK {x.GetName()} ({string.Join(", ", x.Properties.Select(p => p.Name))})"));
        if (property.IsConcurrencyToken) restrictions.Add("Token de concurrencia");
        if (property.GetCollation() is string collation) restrictions.Add($"Collation {collation}");
        var indexEntries = entity.GetIndexes().Where(x => x.Properties.Contains(property))
            .Select(x => $"{x.GetDatabaseName()} ({string.Join(", ", x.Properties.Select(p => p.Name))})" +
                (x.IsUnique ? " UNIQUE" : "") + (x.GetFilter() is string filter ? $" WHERE {filter}" : ""));
        var keyEntries = keys.Where(x => x.Properties.Contains(property)).Select(x =>
            $"{x.GetName()} ({string.Join(", ", x.Properties.Select(p => p.Name))}) " +
            (x == entity.FindPrimaryKey() ? "PK" : "AK UNIQUE"));
        var indexes = string.Join("; ", keyEntries.Concat(indexEntries));
        var defaultSql = property.GetDefaultValueSql() ??
            (property.FindAnnotation(RelationalAnnotationNames.DefaultValue) is not null ? Literal(property.GetDefaultValue()) : "—");
        if (property.FindAnnotation("SqlServer:ValueGenerationStrategy")?.Value?.ToString() == "IdentityColumn")
            defaultSql = "IDENTITY(1,1)";
        var sqlLength = System.Text.RegularExpressions.Regex.Match(property.GetColumnType()!, @"\(([^)]+)\)");
        var length = property.GetPrecision() is int precision ? $"{precision},{property.GetScale() ?? 0}" :
            property.GetMaxLength()?.ToString(CultureInfo.InvariantCulture) ??
            (sqlLength.Success ? sqlLength.Groups[1].Value : "—");
        var description = descriptions.TryGetValue(property.Name, out var text) ? text :
            throw new InvalidOperationException($"Missing description for {table}.{property.Name}");
        if (property.Name == "Name" && table == "AspNetUserTokens") description = "Nombre del token de Identity.";
        dictionary.AppendLine("| " + string.Join(" | ", new[] { column, description, property.GetColumnType()!, length,
            property.IsNullable ? "Sí" : "No", primary ? "Sí" : "No", fkText.Length == 0 ? "—" : fkText,
            restrictions.Count == 0 ? "—" : string.Join("; ", restrictions), indexes.Length == 0 ? "—" : indexes,
            defaultSql }.Select(Escape)) + " |");
        var type = property.GetColumnType()!.Replace("(max)", "").Replace("(", "_").Replace(")", "").Replace(",", "_");
        var markers = new List<string>();
        if (primary) markers.Add("PK");
        if (fks.Length != 0) markers.Add("FK");
        if (entity.GetIndexes().Any(x => x.IsUnique && x.Properties.Count == 1 && x.Properties[0] == property))
            markers.Add("UK");
        er.AppendLine($"        {type} {column}" + (markers.Count == 0 ? "" : " " + string.Join(",", markers)));
    }
    er.AppendLine("    }");
    dictionary.AppendLine();
    foreach (var fk in foreignKeys)
        dictionary.AppendLine($"- FK {fk.GetConstraintName()}: ({string.Join(", ", fk.Properties.Select(x => x.Name))}) → {fk.PrincipalEntityType.GetTableName()}; ON DELETE NO ACTION.");
    dictionary.AppendLine();
}
foreach (var entity in entities)
    foreach (var fk in entity.GetForeignKeys().OrderBy(x => x.GetConstraintName(), StringComparer.Ordinal))
        er.AppendLine($"    {fk.PrincipalEntityType.GetTableName()} {(fk.IsRequired ? "||" : "|o")}--{(fk.IsUnique ? "o|" : "o{")} {entity.GetTableName()} : \"{string.Join("_", fk.Properties.Select(x => x.Name))}\"");
er.AppendLine(new string((char)96, 3));
er.AppendLine().AppendLine("Índices, restricciones CHECK, nulabilidad y claves compuestas en data-dictionary.md. NO ACTION aplica a todas las FK, incluidas las de Identity.");
dictionary.AppendLine("""
## __EFMigrationsHistory

Tabla técnica creada por EF Core al aplicar migraciones; no es entidad de dominio ni de Identity.

| Campo | Descripción | Tipo SQL | Longitud / precisión | Nulo | PK | FK | Restricciones | Índices | Predeterminado SQL |
|---|---|---|---|---|---|---|---|---|---|
| MigrationId | Identificador de migración aplicada | nvarchar(150) | 150 | No | Sí | — | PK___EFMigrationsHistory | PK | — |
| ProductVersion | Versión de EF Core | nvarchar(32) | 32 | No | No | — | — | — | — |
""");
File.WriteAllText(Path.Combine(destination, "data-dictionary.md"), dictionary.ToString(), new UTF8Encoding(false));
File.WriteAllText(Path.Combine(destination, "entity-relationship.md"), er.ToString(), new UTF8Encoding(false));
Console.WriteLine($"Documented {entities.Length} entity tables and {entities.Sum(x => x.GetForeignKeys().Count())} foreign keys.");
