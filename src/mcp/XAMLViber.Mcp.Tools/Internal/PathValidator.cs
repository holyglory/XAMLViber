namespace XAMLViber.Mcp.Tools.Internal;

internal static class PathValidator
{
    public static void EnsureWithin(string solutionRoot, string path)
    {
        var fullPath = Path.GetFullPath(path);
        var root = Path.GetFullPath(solutionRoot);
        var relativePath = Path.GetRelativePath(root, fullPath);

        if (relativePath.StartsWith("..", StringComparison.Ordinal))
            throw new InvalidOperationException($"Path is outside the open solution: {path}");
    }
}
