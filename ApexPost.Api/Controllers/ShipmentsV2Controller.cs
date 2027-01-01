using ApexPost.Api.Services;
using ApexPost.Api.Security;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using ApexPost.Api.Contracts;
using ApexPost.Application.Delivery;
using ApexPost.Domain.Delivery;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace ApexPost.Api.Controllers;
/// <summary>HTTP endpoints for shipment tracking and courier scans.</summary>
[Authorize]
[ProducesResponseType<ProblemDetails>(401)]
[ProducesResponseType<ProblemDetails>(403)]
[ApiController, Route("api/v{version:apiVersion}/shipments"), Tags("Shipments")]
[ApiVersion("2.0")]
[Produces("application/json")]
[ProducesResponseType<ValidationProblemDetails>(400)]
[ProducesResponseType<ProblemDetails>(404)]
[ProducesResponseType<ProblemDetails>(409)]
[ProducesResponseType<ProblemDetails>(415)]
[ProducesResponseType<ProblemDetails>(500)]
public sealed class ShipmentsV2Controller(IShipmentApiService service) : ControllerBase
{
    /// <summary>List shipments with pagination and filters.</summary>
    [HttpGet(Name = "ListShipmentsV2"), EndpointSummary("List shipments with pagination and filters")]
    [ProducesResponseType<PageResponse<ShipmentV2>>(200)]
    public async Task<ActionResult<PageResponse<ShipmentV2>>> List([FromQuery] ShipmentFilter filter, CancellationToken ct)
    {
        var page = await service.ListAsync(filter.Page, filter.PageSize, filter.Status, filter.City, ct);
        return Ok(new PageResponse<ShipmentV2>(page.Items.Select(ResponseMapping.V2).ToArray(), page.Page, page.PageSize, page.TotalCount));
    }

    /// <summary>Fetch a shipment.</summary>
    [HttpGet("{trackingNumber:length(12)}", Name = "GetShipmentV2"), EndpointSummary("Fetch a shipment")]
    [ProducesResponseType<ShipmentV2>(200)]
    public async Task<ActionResult<ShipmentV2>> Get(string trackingNumber, CancellationToken ct) => Ok(ResponseMapping.V2(await service.GetAsync(trackingNumber, ct)));
    /// <summary>Create a shipment.</summary>
    [HttpPost(Name = "CreateShipmentV2"), Consumes("application/json"), EndpointSummary("Create a shipment")]
    [ProducesResponseType<ShipmentV2>(201)]
    public async Task<ActionResult<ShipmentV2>> Create(CreateShipmentRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request.TrackingNumber, request.ToDetails(), ct);
        return CreatedAtAction(nameof(Get), new { trackingNumber = result.TrackingNumber }, ResponseMapping.V2(result));
    }

    /// <summary>Replace all editable shipment details.</summary>
    [HttpPut("{trackingNumber:length(12)}", Name = "ReplaceShipmentV2"), Consumes("application/json"), EndpointSummary("Replace all editable shipment details")]
    [ProducesResponseType<ShipmentV2>(200)]
    public async Task<ActionResult<ShipmentV2>> Replace(string trackingNumber, UpdateShipmentRequest request, CancellationToken ct) => Ok(ResponseMapping.V2(await service.ReplaceAsync(trackingNumber, request.ToDetails(), ct)));
    /// <summary>Advance a shipment through its allowed status transitions.</summary>
    [Authorize(Roles="Courier")]
    [HttpPatch("{trackingNumber:length(12)}/status", Name = "ChangeShipmentStatusV2"), Consumes("application/json"), EndpointSummary("Advance a shipment through its allowed status transitions")]
    [ProducesResponseType<ShipmentV2>(200)]
    public async Task<ActionResult<ShipmentV2>> ChangeStatus(string trackingNumber, UpdateStatusRequest request, CancellationToken ct)
    {
        var version = Request.Headers["If-Match"].ToString().Trim('"');
        try
        {
            var status = Enum.Parse<DeliveryStatus>(request.Status);
            var result = string.IsNullOrEmpty(version)
                ? await service.ChangeStatusAsync(trackingNumber, status, ct)
                : await service.ChangeStatusWithVersionAsync(trackingNumber, status, version, ct);
            return Ok(ResponseMapping.V2(result));
        }
        catch (Exception ex) when (!string.IsNullOrEmpty(version) && (ex is ApexPost.Application.Exceptions.ConcurrencyConflictException or DeliveryConflictException))
        {
            return Conflict(new { detail = "Shipment changed on the server.", current = ResponseMapping.V2(await service.GetAsync(trackingNumber, ct)) });
        }
    }
    /// <summary>Delete a Created shipment.</summary>
    [Authorize(Roles="Admin")]
    [HttpDelete("{trackingNumber:length(12)}", Name = "DeleteShipmentV2"), EndpointSummary("Delete a Created shipment")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(string trackingNumber, CancellationToken ct)
    {
        await service.DeleteAsync(trackingNumber, ct);
        return NoContent();
    }

    /// <summary>Upload scans idempotently using their Part A IDs.</summary>
    [Authorize(Roles="Courier")]
    [ServiceFilter(typeof(CourierOwnershipFilter))]
    [HttpPost("{trackingNumber:length(12)}/scans", Name = "UploadShipmentScansV2"), Tags("Scans"), Consumes("application/json"), EndpointSummary("Upload scans idempotently using their Part A IDs")]
    [ProducesResponseType<ScanUploadResponse>(200)]
    public async Task<ActionResult<ScanUploadResponse>> Upload(string trackingNumber, [FromBody, ValidScanBatch] List<ScanUploadRequest> scans, CancellationToken ct)
    {
        using var span = ShipmentTelemetry.Source.StartActivity("shipments.scans.upload");
        var result = await service.UploadAsync(trackingNumber, scans.Select(s => s.ToInput()).ToArray(), ct);
        span?.SetTag("apexpost.scan.count", scans.Count);
        ShipmentTelemetry.AcceptedScans.Add(result.Accepted);
        return Ok(ResponseMapping.Upload(result));
    }

    /// <summary>Read a shipment's scan history in UTC order.</summary>
    [HttpGet("{trackingNumber:length(12)}/scans", Name = "ListShipmentScansV2"), Tags("Scans"), EndpointSummary("Read a shipment's scan history in UTC order")]
    [ProducesResponseType<ScanResponse[]>(200)]
    public async Task<ActionResult<ScanResponse[]>> Scans(string trackingNumber, CancellationToken ct) => Ok((await service.ScansAsync(trackingNumber, ct)).Select(ResponseMapping.Scan).ToArray());
}
