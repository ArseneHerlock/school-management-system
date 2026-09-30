namespace BillingService.Application.DTOs;
public sealed record CreateInvoiceItemRequest(Guid FeeId,string Description,decimal Quantity,decimal UnitPrice);
public sealed record CreateInvoiceRequest(Guid BillingId,Guid ChildId,Guid PayerId,string InvoiceNumber,DateOnly IssueDate,DateOnly DueDate,IReadOnlyList<CreateInvoiceItemRequest> Items,decimal DiscountAmount);
public sealed record InvoiceResponse(Guid Id,string InvoiceNumber,Guid ChildId,Guid PayerId,decimal SubTotal,decimal DiscountAmount,decimal TotalAmount,decimal PaidAmount,decimal OutstandingAmount,string Status);
