using Dewiride.Erp.Extension.Host.Api;
using Dewiride.Erp.Testing.Sql;

namespace Dewiride.Erp.Extension.Testing;

public sealed class ExtensionTestDatabase() : SqlTestDatabase(ExtensionApi.Modules);
