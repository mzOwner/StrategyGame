namespace Strategy.Ai.Debug;

/// <summary>
/// An in-memory debug log. Each entry is one numbered line.
/// Nothing is sent off the machine. <see cref="Save"/> writes the whole transcript to a file.
/// </summary>
public sealed class DebugLog
{
    private readonly List<string> _lines = [];

    /// <summary>Lines written so far, in order.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>The transcript. Lines are separated by the platform newline.</summary>
    public string Text => string.Join(Environment.NewLine, _lines);

    /// <summary>Appends one line. The category is a short label such as battle, order, or result.</summary>
    public void Write(string category, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentNullException.ThrowIfNull(message);
        if (message.Contains('\n') || message.Contains('\r'))
        {
            throw new ArgumentException("A log entry is one line.", nameof(message));
        }

        _lines.Add($"{_lines.Count + 1,4} {category} {message}");
    }

    /// <summary>Writes <see cref="Text"/> to <paramref name="path"/>, creating the directory when it is missing.</summary>
    public void Save(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, Text);
    }
}
