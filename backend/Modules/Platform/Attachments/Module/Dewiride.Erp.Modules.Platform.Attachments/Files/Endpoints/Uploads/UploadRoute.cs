using Dewiride.Erp.BuildingBlocks.Attachments;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Dewiride.Erp.Modules.Platform.Attachments.Files.Endpoints.Uploads;

// The transport every route that stores one file shares: how long the transfer may take, how many run at once, how large the body may
// be, the multipart body in the contract, and reading the file as it arrives.
internal static class UploadRoute
{
    private const string FormData = "multipart/form-data";

    public static RouteHandlerBuilder ReceivesOneFile(this RouteHandlerBuilder route)
    {
        ArgumentNullException.ThrowIfNull(route);

        route.WithRequestTimeout(TransferEndpoints.TimeoutPolicy)
            .RequireRateLimiting(TransferEndpoints.UploadConcurrencyPolicy)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AddOpenApiOperationTransformer((operation, _, _) =>
            {
                operation.RequestBody = new OpenApiRequestBody
                {
                    Required = true,
                    Description = "The file, as the single part of a multipart/form-data body that carries a file name.",
                    Content = new Dictionary<string, IOpenApiMediaType>(StringComparer.Ordinal)
                    {
                        [FormData] = new OpenApiMediaType
                        {
                            Schema = new OpenApiSchema
                            {
                                Type = JsonSchemaType.Object,
                                Required = new HashSet<string>(StringComparer.Ordinal) { "file" },
                                Properties = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal)
                                {
                                    ["file"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" },
                                },
                            },
                        },
                    },
                };

                return Task.CompletedTask;
            });
        route.Add(endpoint => endpoint.Metadata.Add(new UploadSizeLimit(endpoint.ApplicationServices.GetRequiredService<IOptionsMonitor<AttachmentsOptions>>())));

        return route;
    }

    // Any IOException other than a BadHttpRequestException (the size limit or a malformed body, which the exception handler
    // answers) comes from reading a request body that ended early, as when a proxy cuts an upload short.
    public static async Task<Result<AttachmentDetails>> StoreAsync(HttpRequest request, Func<MultipartFile, Task<Result<AttachmentDetails>>> store, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);

        try
        {
            var file = await MultipartFileReader.ReadFirstFileAsync(request, cancellationToken);

            return file.IsFailure ? file.Error! : await store(file.Value);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException and not BadHttpRequestException && !cancellationToken.IsCancellationRequested)
        {
            return AttachmentErrors.Incomplete;
        }
    }
}
