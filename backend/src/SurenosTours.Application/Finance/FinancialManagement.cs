using SurenosTours.Application.Administration;
using SurenosTours.Application.Security;
using SurenosTours.Application.Transport;
using SurenosTours.Domain.Common;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Application.Finance;

public sealed class FinancialManagement(IFinancialRepository repository)
{
    public static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,
        TimeZoneInfo.FindSystemTimeZoneById("America/Santo_Domingo")).DateTime);
    public static FinancialStatus Status(bool voided, decimal amount, decimal paid) => voided ? FinancialStatus.Voided
        : paid == 0 ? FinancialStatus.Pending : paid >= amount ? FinancialStatus.Paid : FinancialStatus.PartiallyPaid;
    private static SecurityFailure Error(string code, string text, SecurityError kind = SecurityError.Conflict) => new(kind, code, text);
    private static SecurityResult<FinancialChange> Fail(string code, string text, SecurityError kind = SecurityError.Conflict) => SecurityResult<FinancialChange>.Fail(Error(code, text, kind));
    private static SecurityFailure? Invalid(string text) => Error("validation_failed", text, SecurityError.Validation);
    public static bool Money(decimal amount) => amount > 0 && amount <= 9999999999999999.99m && decimal.Round(amount, 2) == amount;
    private static bool Text(string? value, int max) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max;
    public static SecurityFailure? ValidateMovement(MovementRequest r) => !Money(r.Amount) || !Enum.IsDefined(r.Currency) || !Enum.IsDefined(r.PaymentMethod)
        || r.OccurredAt.Year < 1900 || !Text(r.Description, 500) ? Invalid("Revisa importe, moneda, método, fecha y descripción de hasta 500 caracteres.") : null;
    private static bool Page(int page, int size, string? search) => page is >= 1 and <= 100000 && size is >= 1 and <= 100 && (search is null || search.Length <= 254);
    public async Task<SecurityResult<FinancialPage<CategoryResponse>>> CategoriesAsync(CatalogQuery q, CancellationToken ct) => q.Validate() is { } error
        ? SecurityResult<FinancialPage<CategoryResponse>>.Fail(error) : SecurityResult<FinancialPage<CategoryResponse>>.Ok(await repository.CategoriesAsync(q with { Search = q.Search?.Trim() }, ct));
    public async Task<SecurityResult<CategoryResponse>> CategoryAsync(Guid id, CancellationToken ct) => await repository.CategoryAsync(id, ct) is { } item
        ? SecurityResult<CategoryResponse>.Ok(item) : SecurityResult<CategoryResponse>.Fail(Error("category_not_found", "No se encontró la categoría.", SecurityError.NotFound));
    public Task<SecurityResult<CategoryResponse>> SaveCategoryAsync(Guid? id, CategoryRequest r, Guid actor, CancellationToken ct) => !Text(r.Name, 100)
        ? Task.FromResult(SecurityResult<CategoryResponse>.Fail(Invalid("Nombre obligatorio, hasta 100 caracteres.")!)) : repository.SaveCategoryAsync(id, r.Name.Trim(), null, actor, ct);
    public Task<SecurityResult<CategoryResponse>> CategoryStatusAsync(Guid id, CatalogStatusRequest r, Guid actor, CancellationToken ct) => r.IsActive is null
        ? Task.FromResult(SecurityResult<CategoryResponse>.Fail(Invalid("isActive es obligatorio.")!)) : repository.SaveCategoryAsync(id, null, r.IsActive, actor, ct);

    public async Task<SecurityResult<FinancialPage<MovementResponse>>> MovementsAsync(bool income, MovementQuery q, CancellationToken ct)
    {
        DateTimeOffset? from = null, to = null;
        if (q.From is not null) { if (!TransportServices.TryInstant(q.From, out var parsed)) return Bad(); from = parsed; }
        if (q.To is not null) { if (!TransportServices.TryInstant(q.To, out var parsed)) return Bad(); to = parsed; }
        if (!Page(q.Page, q.PageSize, q.Search) || q.ServiceId == Guid.Empty || q.AccountId == Guid.Empty || q.CategoryId == Guid.Empty || income && q.CategoryId.HasValue
            || q.Currency.HasValue && !Enum.IsDefined(q.Currency.Value) || q.PaymentMethod.HasValue && !Enum.IsDefined(q.PaymentMethod.Value) || from.HasValue && to.HasValue && from >= to) return Bad();
        return SecurityResult<FinancialPage<MovementResponse>>.Ok(await repository.MovementsAsync(income, q with { Search = q.Search?.Trim() }, from, to, ct));
        static SecurityResult<FinancialPage<MovementResponse>> Bad() => SecurityResult<FinancialPage<MovementResponse>>.Fail(Invalid("Filtros o paginación no válidos; from/to requieren instantes ISO con zona.")!);
    }
    public async Task<SecurityResult<MovementResponse>> MovementAsync(bool income, Guid id, CancellationToken ct) => await repository.MovementAsync(income, id, ct) is { } item
        ? SecurityResult<MovementResponse>.Ok(item) : SecurityResult<MovementResponse>.Fail(Error("movement_not_found", "No se encontró el movimiento.", SecurityError.NotFound));
    public async Task<SecurityResult<FinancialPage<AccountResponse>>> AccountsAsync(bool receivable, AccountQuery q, CancellationToken ct)
    {
        if (!Page(q.Page, q.PageSize, q.Search) || q.ServiceId == Guid.Empty || q.Currency.HasValue && !Enum.IsDefined(q.Currency.Value)
            || q.Status.HasValue && !Enum.IsDefined(q.Status.Value) || q.DueFrom.HasValue && q.DueTo.HasValue && q.DueFrom > q.DueTo)
            return SecurityResult<FinancialPage<AccountResponse>>.Fail(Invalid("Filtros financieros o paginación no válidos.")!);
        return SecurityResult<FinancialPage<AccountResponse>>.Ok(await repository.AccountsAsync(receivable, q with { Search = q.Search?.Trim() }, Today, ct));
    }
    public async Task<SecurityResult<AccountResponse>> AccountAsync(bool receivable, Guid id, CancellationToken ct) => await repository.AccountAsync(receivable, id, Today, ct) is { } item
        ? SecurityResult<AccountResponse>.Ok(item) : SecurityResult<AccountResponse>.Fail(Error("account_not_found", "No se encontró la cuenta.", SecurityError.NotFound));

    private static async Task<SecurityFailure?> ServiceAsync(IFinancialWork work, Guid? id, CancellationToken ct)
    {
        if (id is null) return null;
        var service = await work.FindAsync<TransportService>(id.Value, ct);
        return service is null ? Error("service_not_found", "No se encontró el servicio.", SecurityError.NotFound)
            : service.Status == ServiceStatus.Cancelled ? Error("cancelled_service", "No se registran operaciones financieras en servicios cancelados.") : null;
    }
    public Task<SecurityResult<FinancialWriteResponse>> CreateMovementAsync(bool income, MovementRequest r, Guid? serviceId, Guid? categoryId, Guid actor, CancellationToken ct)
    {
        var error = ValidateMovement(r) ?? (serviceId == Guid.Empty || categoryId == Guid.Empty || !income && categoryId is null ? Invalid("Asociaciones no válidas.") : null);
        if (error is not null) return Task.FromResult(SecurityResult<FinancialWriteResponse>.Fail(error));
        return repository.MutateAsync(async work =>
        {
            if (await ServiceAsync(work, serviceId, ct) is { } failure) return SecurityResult<FinancialChange>.Fail(failure);
            if (income && serviceId.HasValue)
            {
                if (await work.ReceivableForServiceAsync(serviceId.Value, ct) is not null) return Fail("use_receivable", "Los cobros del servicio se registran exclusivamente mediante su cuenta por cobrar.");
                return Fail("advance_requires_confirmation", "Confirma el servicio para generar su cuenta antes de recibir anticipos; el ingreso directo no permite eludir ese flujo.");
            }
            if (!income && await work.FindAsync<ExpenseCategory>(categoryId!.Value, ct) is not { IsActive: true }) return Fail("inactive_category", "La categoría debe existir y estar activa.");
            FinancialRecord movement = income ? IncomeTransaction.Standalone(r.Amount, r.Currency, r.PaymentMethod, r.OccurredAt, r.Description, serviceId, actor)
                : ExpenseTransaction.Standalone(r.Amount, r.Currency, categoryId!.Value, r.PaymentMethod, r.OccurredAt, r.Description, serviceId, actor);
            work.Add(movement); work.Audit(income ? "IncomeCreated" : "ExpenseCreated", movement.GetType().Name, movement.Id, actor);
            return SecurityResult<FinancialChange>.Ok(new(income ? FinancialResource.Income : FinancialResource.Expense, movement.Id));
        }, Today, ct);
    }
    public Task<SecurityResult<FinancialWriteResponse>> CreatePayableAsync(PayableRequest r, Guid actor, CancellationToken ct)
    {
        if (!Money(r.Amount) || !Enum.IsDefined(r.Currency) || !Text(r.CreditorName, 200) || !Text(r.Description, 500) || r.TransportServiceId == Guid.Empty)
            return Task.FromResult(SecurityResult<FinancialWriteResponse>.Fail(Invalid("Revisa acreedor, descripción, importe, moneda y servicio.")!));
        return repository.MutateAsync(async work =>
        {
            if (await ServiceAsync(work, r.TransportServiceId, ct) is { } failure) return SecurityResult<FinancialChange>.Fail(failure);
            var account = new AccountPayable(r.CreditorName, r.Description, r.Amount, r.Currency, r.DueDate, r.TransportServiceId, actor);
            work.Add(account); work.Audit("AccountPayableCreated", nameof(AccountPayable), account.Id, actor);
            return SecurityResult<FinancialChange>.Ok(new(FinancialResource.Payable, account.Id));
        }, Today, ct);
    }
    public Task<SecurityResult<FinancialWriteResponse>> SettleAsync(bool receivable, Guid id, CollectionRequest r, Guid? categoryId, Guid actor, CancellationToken ct)
    {
        var error = ValidateMovement(r) ?? (!TransportServices.ValidVersion(r.RowVersion) || !receivable && (categoryId is null || categoryId == Guid.Empty) ? Invalid("rowVersion y categoría del pago deben ser válidos.") : null);
        if (error is not null) return Task.FromResult(SecurityResult<FinancialWriteResponse>.Fail(error));
        return repository.MutateAsync(async work =>
        {
            FinancialRecord? account = receivable ? await work.FindAsync<AccountReceivable>(id, ct) : await work.FindAsync<AccountPayable>(id, ct);
            if (account is null) return Fail("account_not_found", "No se encontró la cuenta.", SecurityError.NotFound);
            if (account.IsVoided) return Fail("voided_account", "La cuenta está anulada.");
            if (Convert.ToBase64String(account.RowVersion) != r.RowVersion) return Fail("financial_concurrency_conflict", "La cuenta cambió; consulta su saldo y versión antes de continuar.");
            Guid? serviceId = account is AccountReceivable ar ? ar.TransportServiceId : ((AccountPayable)account).TransportServiceId;
            if (await ServiceAsync(work, serviceId, ct) is { } failure) return SecurityResult<FinancialChange>.Fail(failure);
            if (account is AccountReceivable expected)
            {
                var service = await work.FindAsync<TransportService>(expected.TransportServiceId, ct);
                if (service is null || service.Status is not (ServiceStatus.Confirmed or ServiceStatus.InProgress or ServiceStatus.Completed) || service.Currency != account.Currency || service.AgreedAmount != account.Amount)
                    return Fail("financial_integrity", "La cuenta por cobrar no es consistente con el servicio confirmado.");
            }
            if (account.Currency != r.Currency) return Fail("currency_mismatch", "El movimiento debe tener la moneda de la cuenta.");
            var paid = await work.TotalPaidAsync(receivable, id, ct);
            if (paid < 0 || paid > account.Amount) return Fail("financial_integrity", "El libro de la cuenta requiere revisión.");
            if (r.Amount > account.Amount - paid) return Fail("overpayment", "El importe supera el saldo pendiente.");
            if (!receivable && await work.FindAsync<ExpenseCategory>(categoryId!.Value, ct) is not { IsActive: true }) return Fail("inactive_category", "La categoría debe existir y estar activa.");
            FinancialRecord movement = receivable ? IncomeTransaction.ForAccount((AccountReceivable)account, r.Amount, r.PaymentMethod, r.OccurredAt, r.Description, actor)
                : ExpenseTransaction.ForAccount((AccountPayable)account, r.Amount, categoryId!.Value, r.PaymentMethod, r.OccurredAt, r.Description, actor);
            work.Add(movement); account.RecordLedgerChange(actor);
            work.Audit(receivable ? "CollectionRecorded" : "PaymentRecorded", movement.GetType().Name, movement.Id, actor);
            work.Audit("AccountLedgerChanged", account.GetType().Name, id, actor);
            return SecurityResult<FinancialChange>.Ok(new(receivable ? FinancialResource.Income : FinancialResource.Expense, movement.Id));
        }, Today, ct);
    }
    public Task<SecurityResult<FinancialWriteResponse>> VoidAsync(FinancialResource resource, Guid id, VoidFinancialRequest r, Guid actor, bool administrator, CancellationToken ct)
    {
        if (!administrator) return Task.FromResult(SecurityResult<FinancialWriteResponse>.Fail(Error("forbidden", "La anulación requiere Administrator.", SecurityError.Forbidden)));
        if (!TransportServices.ValidVersion(r.RowVersion) || !Text(r.Reason, 500)) return Task.FromResult(SecurityResult<FinancialWriteResponse>.Fail(Invalid("rowVersion válido y motivo obligatorio de hasta 500 caracteres.")!));
        return repository.MutateAsync(async work =>
        {
            FinancialRecord? entity = resource switch
            {
                FinancialResource.Income => await work.FindAsync<IncomeTransaction>(id, ct), FinancialResource.Expense => await work.FindAsync<ExpenseTransaction>(id, ct),
                FinancialResource.Receivable => await work.FindAsync<AccountReceivable>(id, ct), _ => await work.FindAsync<AccountPayable>(id, ct)
            };
            if (entity is null) return Fail("financial_not_found", "No se encontró el registro financiero.", SecurityError.NotFound);
            if (entity.IsVoided) return SecurityResult<FinancialChange>.Ok(new(resource, id));
            if (Convert.ToBase64String(entity.RowVersion) != r.RowVersion) return Fail("financial_concurrency_conflict", "El registro cambió; consulta su versión actual.");
            if (entity is AccountReceivable receivable)
            {
                if (await work.TotalPaidAsync(true, id, ct) != 0) return Fail("active_movements", "La cuenta tiene cobros vigentes.");
                var service = await work.FindAsync<TransportService>(receivable.TransportServiceId, ct);
                if (service?.Status != ServiceStatus.Cancelled) return Fail("receivable_lifecycle", "La cuenta por cobrar se anula coordinadamente al cancelar el servicio, no de forma independiente.");
            }
            if (entity is AccountPayable && await work.TotalPaidAsync(false, id, ct) != 0) return Fail("active_movements", "La cuenta tiene pagos vigentes.");
            FinancialRecord? owner = entity switch
            {
                IncomeTransaction { AccountReceivableId: { } ownerId } => await work.FindAsync<AccountReceivable>(ownerId, ct),
                ExpenseTransaction { AccountPayableId: { } ownerId } => await work.FindAsync<AccountPayable>(ownerId, ct), _ => null
            };
            if (owner is not null)
            {
                if (owner.IsVoided) return Fail("financial_integrity", "No se modifica el libro de una cuenta anulada.");
                owner.RecordLedgerChange(actor); work.Audit("AccountLedgerChanged", owner.GetType().Name, owner.Id, actor);
            }
            entity.Void(r.Reason, actor); work.Audit("FinancialVoided", entity.GetType().Name, id, actor, r.Reason);
            return SecurityResult<FinancialChange>.Ok(new(resource, id));
        }, Today, ct);
    }
}
