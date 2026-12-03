namespace CursorTyper;

internal static class AppAssets
{
    private const string IconResourceName = "CursorTyper.Assets.CursorTyper.ico";

    internal static Icon CreateIcon()
    {
        var assembly = typeof(AppAssets).Assembly;
        using var stream = assembly.GetManifestResourceStream(IconResourceName);
        if (stream is not null)
        {
            return new Icon(stream);
        }

        var executablePath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(executablePath))
        {
            var executableIcon = Icon.ExtractAssociatedIcon(executablePath);
            if (executableIcon is not null)
            {
                return (Icon)executableIcon.Clone();
            }
        }

        return (Icon)SystemIcons.Application.Clone();
    }
}
