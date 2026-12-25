using Dewiride.Erp.Host.Composition;
using Dewiride.Erp.Host.Composition.Migrator;

return await MigratorApplication.RunAsync(args, typeof(Program).Assembly, Modules.All);
