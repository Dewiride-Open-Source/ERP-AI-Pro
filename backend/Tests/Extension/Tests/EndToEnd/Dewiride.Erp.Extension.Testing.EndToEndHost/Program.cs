using Dewiride.Erp.Extension.Host.Api;
using Dewiride.Erp.Extension.Testing;
using Dewiride.Erp.Testing.EndToEnd;

await EndToEndHost.RunAsync<ExtensionApi, ExtensionApiFactory>(args, Environment.GetEnvironmentVariable, ExtensionApi.Modules, ExtensionApiFactory.ForEnvironment);
