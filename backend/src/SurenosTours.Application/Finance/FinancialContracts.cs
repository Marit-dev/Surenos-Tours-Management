using System.Text.Json.Serialization;
using SurenosTours.Application.Administration;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Common;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Application.Finance;

public enum FinancialStatus { Pending = 1, PartiallyPaid = 2, Paid = 3, Voided = 4 }
public enum FinancialResource { Income, Expense, Receivable, Payable }

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CategoryRequest(string Name);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record MovementRequest(decimal Amount, Currency Currency, PaymentMethod PaymentMethod, DateTimeOffset OccurredAt, string Description);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record IncomeRequest(decimal Amount, Currency Currency, PaymentMethod PaymentMethod, DateTimeOffset OccurredAt, string Description, Guid? TransportServiceId = null)
    : MovementRequest(Amount, Currency, PaymentMethod, OccurredAt, Description);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ExpenseRequest(decimal Amount, Currency Currency, PaymentMethod PaymentMethod, DateTimeOffset OccurredAt, string Description, Guid ExpenseCategoryId, Guid? TransportServiceId = null)
    : MovementRequest(Amount, Currency, PaymentMethod, OccurredAt, Description);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record CollectionRequest(decimal Amount, Currency Currency, PaymentMethod PaymentMethod, DateTimeOffset OccurredAt, string Description, string RowVersion)
    : MovementRequest(Amount, Currency, PaymentMethod, OccurredAt, Description);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PaymentRequest(decimal Amount, Currency Currency, PaymentMethod PaymentMethod, DateTimeOffset OccurredAt, string Description, string RowVersion, Guid ExpenseCategoryId)
    : CollectionRequest(Amount, Currency, PaymentMethod, OccurredAt, Description, RowVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PayableRequest(string CreditorName, string Description, decimal Amount, Currency Currency, DateOnly? DueDate = null, Guid? TransportServiceId = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record VoidFinancialRequest(string RowVersion, string Reason);
public sealed record MovementQuery(int Page = 1, int PageSize = 20, string? Search = null, string? From = null, string? To = null,
    Currency? Currency = null, PaymentMethod? PaymentMethod = null, Guid? ServiceId = null, bool? IsVoided = null, Guid? CategoryId = null, Guid? AccountId = null);
public sealed record AccountQuery(int Page = 1, int PageSize = 20, string? Search = null, Currency? Currency = null,
    FinancialStatus? Status = null, DateOnly? DueFrom = null, DateOnly? DueTo = null, bool? Overdue = null, Guid? ServiceId = null);
public sealed record FinancialPage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
public sealed record CategoryResponse(Guid Id, string Name, bool IsActive);
public sealed record MovementResponse(Guid Id, decimal Amount, Currency Currency, PaymentMethod PaymentMethod, DateTimeOffset OccurredAt,
    string Description, Guid? DirectServiceId, Guid? AccountId, Guid? ResolvedServiceId, string? ServiceCode, Guid? ExpenseCategoryId,
    string? ExpenseCategoryName, bool IsVoided, string? VoidReason, DateTimeOffset? VoidedAt, Guid? VoidedByUserId, string RowVersion);
public sealed record AccountResponse(Guid Id, string Counterparty, string Description, Guid? TransportServiceId, string? ServiceCode,
    decimal OriginalAmount, Currency Currency, decimal TotalPaid, decimal OutstandingBalance, FinancialStatus Status, DateOnly? DueDate,
    bool IsOverdue, bool IsVoided, string? VoidReason, DateTimeOffset? VoidedAt, Guid? VoidedByUserId, string RowVersion);
public sealed record FinancialChange(FinancialResource Resource, Guid Id);
// A collection/payment returns the SINGLE movement and the updated account, never a second transaction.
public sealed record FinancialWriteResponse(MovementResponse? Movement, AccountResponse? Account);

public interface IFinancialWork
{
    Task<T?> FindAsync<T>(Guid id, CancellationToken ct) where T : AuditableEntity;
    Task<AccountReceivable?> ReceivableForServiceAsync(Guid serviceId, CancellationToken ct);
    Task<decimal> TotalPaidAsync(bool receivable, Guid accountId, CancellationToken ct);
    void Add(AuditableEntity entity);
    void Audit(string action, string entityType, Guid id, Guid actor, string? reason = null);
}
public interface IFinancialRepository
{
    Task<FinancialPage<CategoryResponse>> CategoriesAsync(CatalogQuery query, CancellationToken ct);
    Task<CategoryResponse?> CategoryAsync(Guid id, CancellationToken ct);
    Task<SecurityResult<CategoryResponse>> SaveCategoryAsync(Guid? id, string? name, bool? active, Guid actor, CancellationToken ct);
    Task<FinancialPage<MovementResponse>> MovementsAsync(bool income, MovementQuery query, DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct);
    Task<MovementResponse?> MovementAsync(bool income, Guid id, CancellationToken ct);
    Task<FinancialPage<AccountResponse>> AccountsAsync(bool receivable, AccountQuery query, DateOnly today, CancellationToken ct);
    Task<AccountResponse?> AccountAsync(bool receivable, Guid id, DateOnly today, CancellationToken ct);
    Task<SecurityResult<FinancialWriteResponse>> MutateAsync(Func<IFinancialWork, Task<SecurityResult<FinancialChange>>> change, DateOnly today, CancellationToken ct);
}
