using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Milvasoft.Components.Excel;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Components.Rest.Request;
using Milvasoft.Core.Abstractions.Localization;
using Milvasoft.Core.Helpers;
using Milvasoft.Core.Utils.Constants;
using Milvasoft.Interception.Interceptors.Response;
using Storeasy.Application.Dtos.ExportDtos;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Extensions;
using System.Reflection;
using System.Text.Json;

namespace Storeasy.Infrastructure.Services;

/// <summary>
/// Used to export data. 
/// </summary>
/// <param name="serviceProvider"></param>
public class ExportService(IServiceProvider serviceProvider) : IExportService
{
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly IMilvaLocalizer _localizer = serviceProvider.GetService<IMilvaLocalizer>();
    private readonly IHttpContextAccessor _httpContextAccessor = serviceProvider.GetService<IHttpContextAccessor>();
    private readonly IMediator _mediator = serviceProvider.GetService<IMediator>();
    private readonly IExcelExporter _excelExporter = serviceProvider.GetService<IExcelExporter>();

    /// <summary>
    /// Dynamically creates an excel file according to the export type.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<Response<ExportResult>> DynamicExportToExcelAsync(ExportRequest request, CancellationToken cancellationToken)
    {
        _httpContextAccessor.HttpContext.ThrowIfCurrentUserNotAuthorized(request.GetRequiredPermissions());

        if (!request.IsValid())
            return Response<ExportResult>.Error(null, MessageKey.InvalidParameterException);

        var query = request.ListRequest == null
            ? Activator.CreateInstance(request.GetQueryType())
            : JsonSerializer.Deserialize(JsonSerializer.Serialize(request.ListRequest), request.GetQueryType());

        // Bound the export size: an unbounded RowCount would materialize the whole table into one workbook,
        // and a missing one would fall back to the list endpoint's default page size.
        if (query is ListRequest listRequest && (listRequest.RowCount == null || listRequest.RowCount > GlobalConstant.MaxExportRowCount))
            listRequest.RowCount = GlobalConstant.MaxExportRowCount;

        var queryResponse = await _mediator.Send(query, cancellationToken);

        var fileName = _localizer[$"ExportType.{request.ExportType}"];

        var excelStream = ExportToExcel((IHasMetadata)queryResponse, fileName);

        if (excelStream == null)
            return Response<ExportResult>.Error(null, MessageKey.NoDataToExport);

        var fileNameWithExtension = $"{fileName}_{DateTime.UtcNow:dd-MM-yyyy-HH-mm}.xlsx";

        var exportDto = new ExportResult
        {
            FileStream = excelStream,
            MimeType = FileHelper.MimeTypeHelper.GetMimeType(fileNameWithExtension),
            FileName = FileHelper.GetFileName(fileNameWithExtension)
        };

        return Response<ExportResult>.Success(exportDto);
    }

    /// <summary>
    /// Exports the data to excel.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="response"></param>
    /// <param name="pageName"></param>
    /// <returns></returns>
    public MemoryStream ExportToExcel<T>(ListResponse<T> response, string pageName = null) where T : class => ExportToExcel(hasMetadataResponse: response, pageName);

    /// <summary>
    /// Exports the data to excel.
    /// </summary>
    /// <param name="hasMetadataResponse"></param>
    /// <param name="pageName"></param>
    /// <returns></returns>
    public MemoryStream ExportToExcel(IHasMetadata hasMetadataResponse, string pageName = null)
    {
        _httpContextAccessor.HttpContext.Request.Headers.Remove(GlobalConstant.GenerateMetadataHeaderKey);
        _httpContextAccessor.HttpContext.Request.Headers.TryAdd(GlobalConstant.GenerateMetadataHeaderKey, "true");

        var generator = new ResponseMetadataGenerator(_serviceProvider);
        generator.GenerateMetadata(hasMetadataResponse);

        _httpContextAccessor.HttpContext.Request.Headers.Remove(GlobalConstant.GenerateMetadataHeaderKey);

        // The row type is only known at runtime.
        return Export((dynamic)hasMetadataResponse, pageName);
    }

    private MemoryStream Export<T>(Response<List<T>> response, string sheetName)
    {
        if (response.Data is not { Count: > 0 })
            return null;

        // The default value stands in for a display format without a value, not for every empty cell. Decimals never use their display format.
        foreach (var metadata in response.Metadatas.Where(m => string.IsNullOrWhiteSpace(m.DisplayFormat) || IsDecimal<T>(m.Name)))
            metadata.DefaultValue = null;

        var options = new ExcelExportOptions
        {
            SheetName = sheetName,
            WriteValuesAsText = true,
            ColumnWidthSampleSize = int.MaxValue,
            MaxRowCount = int.MaxValue
        };

        options.ExcludedProperties.Add(EntityPropertyNames.Id);

        return _excelExporter.Export(new ListResponse<T> { Data = response.Data, Metadatas = response.Metadatas }, options);
    }

    private static bool IsDecimal<T>(string propertyName)
    {
        var propertyType = typeof(T).GetProperty(propertyName, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance)?.PropertyType;

        return propertyType == typeof(decimal) || propertyType == typeof(decimal?);
    }
}
