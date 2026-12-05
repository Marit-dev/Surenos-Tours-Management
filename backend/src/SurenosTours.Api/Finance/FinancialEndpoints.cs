using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SurenosTours.Api.Security;
using SurenosTours.Application.Administration;
using SurenosTours.Application.Finance;
using SurenosTours.Application.Security;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Api.Finance;

internal static class FinancialEndpoints
{
    private static Guid Actor(HttpContext c) => Guid.Parse(c.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static bool Admin(HttpContext c) => c.User.IsInRole(SecurityRoles.Administrator);
    private static RouteHandlerBuilder Responses<T>(RouteHandlerBuilder endpoint, int success = 200) => endpoint.Produces<T>(success)
        .ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409).ProducesProblem(503);
    public static void MapFinancialEndpoints(this WebApplication app)
    {
        var categories = app.MapGroup("/api/expense-categories").WithTags("expense-categories")
            .RequireAuthorization(SecurityPolicies.ManageAdministration).AddEndpointFilter<CsrfFilter>();
        Responses<FinancialPage<CategoryResponse>>(categories.MapGet("", async (int? page, int? pageSize, string? search, bool? isActive, FinancialManagement service, CancellationToken ct) =>
            ApiResults.From(await service.CategoriesAsync(new(page ?? 1, pageSize ?? 20, search, isActive), ct))));
        Responses<CategoryResponse>(categories.MapGet("/{id:guid}", async (Guid id, FinancialManagement service, CancellationToken ct) => ApiResults.From(await service.CategoryAsync(id, ct))));
        Responses<CategoryResponse>(categories.MapPost("", async (CategoryRequest request, HttpContext c, FinancialManagement service, CancellationToken ct) =>
        {
            var result = await service.SaveCategoryAsync(null, request, Actor(c), ct);
            return ApiResults.From(result, location: result.Value is null ? null : $"/api/expense-categories/{result.Value.Id}");
        }), 201);
        Responses<CategoryResponse>(categories.MapPut("/{id:guid}", async (Guid id, CategoryRequest request, HttpContext c, FinancialManagement service, CancellationToken ct) => ApiResults.From(await service.SaveCategoryAsync(id, request, Actor(c), ct))));
        Responses<CategoryResponse>(categories.MapPatch("/{id:guid}/status", async (Guid id, CatalogStatusRequest request, HttpContext c, FinancialManagement service, CancellationToken ct) => ApiResults.From(await service.CategoryStatusAsync(id, request, Actor(c), ct))));

        foreach (var income in new[] { true, false })
        {
            var path = income ? "/api/incomes" : "/api/expenses";
            var resource = income ? FinancialResource.Income : FinancialResource.Expense;
            var group = app.MapGroup(path).WithTags(income ? "incomes" : "expenses").RequireAuthorization(SecurityPolicies.RecordFinancialMovements).AddEndpointFilter<CsrfFilter>();
            Responses<FinancialPage<MovementResponse>>(group.MapGet("", async (int? page, int? pageSize, string? search, string? from, string? to,
                Currency? currency, PaymentMethod? paymentMethod, Guid? serviceId, bool? isVoided, Guid? categoryId, Guid? accountId, FinancialManagement service, CancellationToken ct) =>
                ApiResults.From(await service.MovementsAsync(income, new(page ?? 1, pageSize ?? 20, search, from, to, currency, paymentMethod, serviceId, isVoided, categoryId, accountId), ct))));
            Responses<MovementResponse>(group.MapGet("/{id:guid}", async (Guid id, FinancialManagement service, CancellationToken ct) => ApiResults.From(await service.MovementAsync(income, id, ct))));
            if (income)
                Responses<FinancialWriteResponse>(group.MapPost("", async (IncomeRequest request, HttpContext c, FinancialManagement service, CancellationToken ct) =>
                {
                    var result = await service.CreateMovementAsync(true, request, request.TransportServiceId, null, Actor(c), ct);
                    return ApiResults.From(result, location: result.Value?.Movement is { } movement ? path + "/" + movement.Id : null);
                }), 201).WithSummary("Registrar dinero recibido independiente; cobros de servicios mediante su cuenta.");
            else
                Responses<FinancialWriteResponse>(group.MapPost("", async (ExpenseRequest request, HttpContext c, FinancialManagement service, CancellationToken ct) =>
                {
                    var result = await service.CreateMovementAsync(false, request, request.TransportServiceId, request.ExpenseCategoryId, Actor(c), ct);
                    return ApiResults.From(result, location: result.Value?.Movement is { } movement ? path + "/" + movement.Id : null);
                }), 201).WithSummary("Registrar un gasto independiente o directamente asociado a un servicio no cancelado.");
            Responses<FinancialWriteResponse>(group.MapPost("/{id:guid}/void", async (Guid id, VoidFinancialRequest request, HttpContext c, FinancialManagement service, CancellationToken ct) =>
                ApiResults.From(await service.VoidAsync(resource, id, request, Actor(c), Admin(c), ct)))).RequireAuthorization(SecurityPolicies.VoidFinancialMovements);
        }
        foreach (var receivable in new[] { true, false })
        {
            var path = receivable ? "/api/accounts-receivable" : "/api/accounts-payable";
            var resource = receivable ? FinancialResource.Receivable : FinancialResource.Payable;
            var group = app.MapGroup(path).WithTags(receivable ? "accounts-receivable" : "accounts-payable")
                .RequireAuthorization(SecurityPolicies.RecordFinancialMovements).AddEndpointFilter<CsrfFilter>();
            Responses<FinancialPage<AccountResponse>>(group.MapGet("", async (int? page, int? pageSize, string? search, Currency? currency,
                FinancialStatus? status, DateOnly? dueFrom, DateOnly? dueTo, bool? overdue, Guid? serviceId, FinancialManagement service, CancellationToken ct) =>
                ApiResults.From(await service.AccountsAsync(receivable, new(page ?? 1, pageSize ?? 20, search, currency, status, dueFrom, dueTo, overdue, serviceId), ct))));
            Responses<AccountResponse>(group.MapGet("/{id:guid}", async (Guid id, FinancialManagement service, CancellationToken ct) => ApiResults.From(await service.AccountAsync(receivable, id, ct))));
            Responses<FinancialWriteResponse>(group.MapPost("/{id:guid}/void", async (Guid id, VoidFinancialRequest request, HttpContext c, FinancialManagement service, CancellationToken ct) =>
                ApiResults.From(await service.VoidAsync(resource, id, request, Actor(c), Admin(c), ct)))).RequireAuthorization(SecurityPolicies.VoidFinancialMovements);
            if (receivable)
                Responses<FinancialWriteResponse>(group.MapPost("/{id:guid}/collections", async (Guid id, CollectionRequest request, HttpContext c, FinancialManagement service, CancellationToken ct) =>
                {
                    var result = await service.SettleAsync(true, id, request, null, Actor(c), ct);
                    return ApiResults.From(result, location: result.Value?.Movement is { } movement ? "/api/incomes/" + movement.Id : null);
                }), 201).WithSummary("Registrar un cobro único y devolver saldo/versión actualizados.");
            else
            {
                Responses<FinancialWriteResponse>(group.MapPost("", async (PayableRequest request, HttpContext c, FinancialManagement service, CancellationToken ct) =>
                {
                    var result = await service.CreatePayableAsync(request, Actor(c), ct);
                    return ApiResults.From(result, location: result.Value?.Account is { } account ? path + "/" + account.Id : null);
                }), 201).WithSummary("Registrar obligación; no genera un gasto.");
                Responses<FinancialWriteResponse>(group.MapPost("/{id:guid}/payments", async (Guid id, PaymentRequest request, HttpContext c, FinancialManagement service, CancellationToken ct) =>
                {
                    var result = await service.SettleAsync(false, id, request, request.ExpenseCategoryId, Actor(c), ct);
                    return ApiResults.From(result, location: result.Value?.Movement is { } movement ? "/api/expenses/" + movement.Id : null);
                }), 201).WithSummary("Registrar un pago único con categoría activa y devolver el saldo.");
            }
        }
    }
}
