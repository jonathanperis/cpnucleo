namespace Architecture.Tests;

internal static class RepoPaths
{
    public static string Root { get; } = LocateRepositoryRoot();

    public static string Path(string relativePath) =>
        System.IO.Path.Join(Root, relativePath);

    public static string Read(string relativePath) =>
        File.ReadAllText(Path(relativePath));

    private static string LocateRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(System.IO.Path.Join(directory.FullName, "cpnucleo.slnx")))
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull("the tests should run from inside the cpnucleo repository output tree");
        return directory!.FullName;
    }
}
