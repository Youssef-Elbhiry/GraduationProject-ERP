using System.Security.Claims;
using ERP.Application.Invoice;
using ERP.Application.Invoice.Dtos;
using ERP.Application.Common;
using ERP.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

[ApiController]
[Route("api/invoices")]
public class InvoiceController(IInvoiceService invoiceService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = UserRole.Accountant)]
    public async Task<IActionResult> Create(
        CreateInvoiceDto dto,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await invoiceService.CreateAsync(dto, userId, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value!.Id },
            result.Value);
    }

    [HttpPost("{id:int}/issue")]
    [Authorize(Roles = UserRole.Accountant)]
    public async Task<IActionResult> Issue(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await invoiceService.IssueAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = UserRole.Accountant)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await invoiceService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return NoContent();
    }

    [HttpGet]
    [Authorize(Roles = UserRole.Accountant + "," + UserRole.Sales)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? customerUserId,
        [FromQuery] InvoiceStatus? status,
        [FromQuery] PageQuery pageQuery,
        CancellationToken cancellationToken)
    {
        var invoices = await invoiceService.GetAllAsync(
            customerUserId,
            status,
            cancellationToken,
            pageQuery);

        return Ok(invoices);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = UserRole.Accountant + "," + UserRole.Sales)]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var invoice = await invoiceService.GetByIdAsync(id, cancellationToken);
        if (invoice is null)
        {
            return NotFound("Invoice not found.");
        }

        return Ok(invoice);
    }

    [HttpPost("{id:int}/payments")]
    [Authorize(Roles = UserRole.Accountant)]
    public async Task<IActionResult> RecordPayment(
        int id,
        CreatePaymentDto dto,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await invoiceService.RecordPaymentAsync(
            id,
            dto,
            userId,
            cancellationToken);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }

    [HttpGet("{id:int}/payments")]
    [Authorize(Roles = UserRole.Accountant)]
    public async Task<IActionResult> GetPayments(
        int id,
        [FromQuery] PageQuery pageQuery,
        CancellationToken cancellationToken)
    {
        var payments = await invoiceService.GetPaymentsAsync(
            id,
            cancellationToken,
            pageQuery);
        if (payments is null)
        {
            return NotFound("Invoice not found.");
        }

        return Ok(payments);
    }

    [HttpGet("~/api/me/invoices")]
    [Authorize(Roles = UserRole.Customer)]
    public async Task<IActionResult> GetMyInvoices(
        [FromQuery] PageQuery pageQuery,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var invoices = await invoiceService.GetAllAsync(
            userId,
            InvoiceStatus.Issued,
            cancellationToken,
            pageQuery);

        return Ok(invoices);
    }

    [HttpGet("~/api/me/invoices/{id:int}")]
    [Authorize(Roles = UserRole.Customer)]
    public async Task<IActionResult> GetMyInvoice(
        int id,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var invoice = await invoiceService.GetMyInvoiceAsync(
            id,
            userId,
            cancellationToken);
        if (invoice is null)
        {
            return NotFound("Invoice not found.");
        }

        return Ok(invoice);
    }

    [HttpGet("~/api/customers/{customerUserId}/statement")]
    [Authorize(Roles = UserRole.Accountant)]
    public async Task<IActionResult> GetCustomerStatement(
        string customerUserId,
        CancellationToken cancellationToken)
    {
        var statement = await invoiceService.GetStatementAsync(
            customerUserId,
            cancellationToken);

        return Ok(statement);
    }
}
