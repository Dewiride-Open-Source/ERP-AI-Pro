using Dewiride.Erp.Host.Composition;
using Dewiride.Erp.Host.Composition.Api;
using Dewiride.Erp.Host.Composition.Api.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi("erp", ErpOpenApiDocument.Configure);
builder.AddErpApi(typeof(Program).Assembly, Modules.All);

var app = builder.Build();

app.UseErpApi();

app.Run();

public partial class Program;
