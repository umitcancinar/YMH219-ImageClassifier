namespace Ymh219ImageClassifier;

public static class ProjectPaths
{
    public static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string projectFile = Path.Combine(directory.FullName, "YMH219-ImageClassifier.csproj");
            if (File.Exists(projectFile))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return AppContext.BaseDirectory;
    }

    public static string Dataset() => Path.Combine(Root(), "dataset");

    public static string ModelFile() => Path.Combine(Root(), "models", "image-classifier.zip");

    public static string LabelsFile() => Path.Combine(Root(), "models", "labels.txt");

    public static string Workspace() => Path.Combine(Root(), "models", "workspace");
}
