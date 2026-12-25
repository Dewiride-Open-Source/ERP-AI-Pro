using Dewiride.Erp.Extension.Host.Api;
using Dewiride.Erp.Host.Composition.Api;
using Dewiride.Erp.Host.Composition.Api.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi("erp", ErpOpenApiDocument.Configure);
builder.AddErpApi(typeof(ExtensionApi).Assembly, ExtensionApi.Modules);

var app = builder.Build();

app.UseErpApi();

app.Run();
