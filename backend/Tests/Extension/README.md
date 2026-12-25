# Tests / Extension

A program that composes the Community's modules and one more, built from a source tree of its own, the way anybody hosting the ERP adds modules without changing this repository ([Composing more modules](../../../docs/architecture/composing-more-modules.md)). It proves the public entry points such a program uses; nothing of it is part of an image.

| Folder | Holds |
|---|---|
| `Directory.Build.props` | the tree's root namespace, `Dewiride.Erp.Extension` (`ErpRootNamespace`) |
| `Hosts/Api/` | the API program: `ExtensionApi.Modules` is the Community's list and `NotebookModule` |
| `Modules/Samples/Notebook/` | the one module of its own, with the four projects every module has ([README](Modules/Samples/Notebook/README.md)) |
| `Tests/Architecture/` | the architecture rules over this tree's modules and folder, and the planted breaches they report |
| `Tests/EndToEnd/` | the API program Playwright starts for the web app that has the module's page |
| `Tests/Shared/` | the test hosts and the test database of the program |

Migrations of the tree are written with `node scripts/ef/ef.ts add <Name> --context samples-notebook --tree backend/Tests/Extension --startup-project Hosts/Api/Dewiride.Erp.Extension.Host.Api`.
