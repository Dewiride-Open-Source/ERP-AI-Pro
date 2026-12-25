namespace Dewiride.Erp.ArchitectureRules;

public sealed class SourceTree(string root)
{
    private const string ModulesFolder = "Modules";

    private static readonly string[] SourceRoots = ["BuildingBlocks", "Hosts", ModulesFolder, "Tests"];

    private static readonly string[] GeneratedSegments = ["bin", "obj", "Migrations"];

    public string Root { get; } = Path.GetFullPath(root);

    public IEnumerable<string> SourceFiles() =>
        SourceRoots
            .Select(folder => Path.Combine(Root, folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
            .Where(file => !IsGenerated(file));

    public IEnumerable<string> ModuleFolders()
    {
        var modules = Path.Combine(Root, ModulesFolder);

        return Directory.Exists(modules) ? Directory.EnumerateDirectories(modules).SelectMany(Directory.EnumerateDirectories) : [];
    }

    public string? ProjectDirectory(string file)
    {
        for (var directory = Path.GetDirectoryName(file); directory is not null && directory.StartsWith(Root, StringComparison.OrdinalIgnoreCase); directory = Path.GetDirectoryName(directory))
        {
            if (Directory.EnumerateFiles(directory, "*.csproj").Any())
            {
                return directory;
            }
        }

        return null;
    }

    public string Relative(string path) => Path.GetRelativePath(Root, path).Replace('\\', '/');

    private bool IsGenerated(string file) => Relative(file).Split('/').Any(segment => GeneratedSegments.Contains(segment, StringComparer.Ordinal));
}
