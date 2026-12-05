using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SurenosTours.Application.Administration;
using SurenosTours.Application.Finance;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Common;
using SurenosTours.Domain.Entities;
using SurenosTours.Infrastructure.Persistence;

namespace SurenosTours.Infrastructure.Finance;

internal sealed partial class FinancialRepository(ApplicationDbContext database) : IFinancialRepository, IFinancialWork
{
    public Task<T?> FindAsync<T>(Guid id, CancellationToken ct) where T : AuditableEntity => database.Set<T>().SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<AccountReceivable?> ReceivableForServiceAsync(Guid serviceId, CancellationToken ct) => database.AccountsReceivable.SingleOrDefaultAsync(x => x.TransportServiceId == serviceId, ct);
    public async Task<decimal> TotalPaidAsync(bool receivable, Guid id, CancellationToken ct) => receivable
        ? await database.IncomeTransactions.Where(x => x.AccountReceivableId == id && !x.IsVoided).SumAsync(x => (decimal?)x.Amount, ct) ?? 0
        : await database.ExpenseTransactions.Where(x => x.AccountPayableId == id && !x.IsVoided).SumAsync(x => (decimal?)x.Amount, ct) ?? 0;
    public void Add(AuditableEntity entity) => database.Add(entity);
    public void Audit(string action, string entityType, Guid id, Guid actor, string? reason = null) => database.AuditLogs.Add(new AuditLog(action, entityType, id,
        reason is null ? "Operación financiera." : "Anulación financiera: " + reason.Trim(), actor));

    public async Task<SecurityResult<FinancialWriteResponse>> MutateAsync(Func<IFinancialWork, Task<SecurityResult<FinancialChange>>> change, DateOnly today, CancellationToken ct)
    {
        await using var transaction = await OperationalTransactions.BeginAsync(database, ct);
        try
        {
            var result = await change(this);
            if (result.Failure is { } failure) return SecurityResult<FinancialWriteResponse>.Fail(failure);
            await database.SaveChangesAsync(ct);
            var target = result.Value!;
            var movement = target.Resource is FinancialResource.Income or FinancialResource.Expense
                ? await MovementAsync(target.Resource == FinancialResource.Income, target.Id, ct) : null;
            var account = movement?.AccountId is { } accountId ? await AccountAsync(target.Resource == FinancialResource.Income, accountId, today, ct)
                : target.Resource is FinancialResource.Receivable or FinancialResource.Payable ? await AccountAsync(target.Resource == FinancialResource.Receivable, target.Id, today, ct) : null;
            await transaction.CommitAsync(ct);
            return SecurityResult<FinancialWriteResponse>.Ok(new(movement, account));
        }
        catch (DbUpdateConcurrencyException) { return Conflict("financial_concurrency_conflict", "El registro cambió durante la operación; consulta su estado."); }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 }) { return Conflict("financial_uniqueness_conflict", "Conflicto de unicidad financiera; consulta el resultado antes de reintentar."); }
    }
    private static SecurityResult<FinancialWriteResponse> Conflict(string code, string text) => SecurityResult<FinancialWriteResponse>.Fail(new(SecurityError.Conflict, code, text));

    public async Task<FinancialPage<CategoryResponse>> CategoriesAsync(CatalogQuery q, CancellationToken ct)
    {
        var found = database.ExpenseCategories.AsNoTracking();
        if (!string.IsNullOrEmpty(q.Search)) found = found.Where(x => x.Name.Contains(q.Search));
        if (q.IsActive.HasValue) found = found.Where(x => x.IsActive == q.IsActive);
        var count = await found.CountAsync(ct);
        var items = await found.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).Select(x => new CategoryResponse(x.Id, x.Name, x.IsActive)).ToListAsync(ct);
        return new(items, q.Page, q.PageSize, count);
    }
    public Task<CategoryResponse?> CategoryAsync(Guid id, CancellationToken ct) => database.ExpenseCategories.AsNoTracking().Where(x => x.Id == id).Select(x => new CategoryResponse(x.Id, x.Name, x.IsActive)).SingleOrDefaultAsync(ct);
    public async Task<SecurityResult<CategoryResponse>> SaveCategoryAsync(Guid? id, string? name, bool? active, Guid actor, CancellationToken ct)
    {
        await using var transaction = await OperationalTransactions.BeginAsync(database, ct);
        ExpenseCategory category;
        if (id.HasValue)
        {
            var found = await FindAsync<ExpenseCategory>(id.Value, ct);
            if (found is null) return SecurityResult<CategoryResponse>.Fail(new(SecurityError.NotFound, "category_not_found", "No se encontró la categoría."));
            category = found;
            if (name is not null) category.Update(name, actor);
            else if (active!.Value == category.IsActive) return SecurityResult<CategoryResponse>.Ok(new(category.Id, category.Name, category.IsActive));
            else if (active.Value) category.Activate(actor); else category.Deactivate(actor);
        }
        else { category = new ExpenseCategory(name!, actor); database.Add(category); }
        Audit(id is null ? "ExpenseCategoryCreated" : name is not null ? "ExpenseCategoryUpdated" : active!.Value ? "ExpenseCategoryActivated" : "ExpenseCategoryDeactivated", nameof(ExpenseCategory), category.Id, actor);
        await database.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        return SecurityResult<CategoryResponse>.Ok(new(category.Id, category.Name, category.IsActive));
    }
}
