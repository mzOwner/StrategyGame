namespace Strategy.Engine.Graphics;

/// <summary>
/// Built-in 5x7 debug glyphs. The font is generated in code so labels do not need a content-pipeline font.
/// </summary>
public static class DebugFont
{
    /// <summary>Glyph width in source pixels.</summary>
    public const int GlyphWidth = 5;

    /// <summary>Glyph height in source pixels.</summary>
    public const int GlyphHeight = 7;

    private const string Atlas = """
        A|.###.|#...#|#...#|#####|#...#|#...#|#...#
        B|####.|#...#|#...#|####.|#...#|#...#|####.
        C|.###.|#...#|#....|#....|#....|#...#|.###.
        D|####.|#...#|#...#|#...#|#...#|#...#|####.
        E|#####|#....|#....|####.|#....|#....|#####
        F|#####|#....|#....|####.|#....|#....|#....
        G|.###.|#...#|#....|#.###|#...#|#...#|.###.
        H|#...#|#...#|#...#|#####|#...#|#...#|#...#
        I|#####|..#..|..#..|..#..|..#..|..#..|#####
        J|..###|...#.|...#.|...#.|#..#.|#..#.|.##..
        K|#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#
        L|#....|#....|#....|#....|#....|#....|#####
        M|#...#|##.##|#.#.#|#...#|#...#|#...#|#...#
        N|#...#|##..#|#.#.#|#..##|#...#|#...#|#...#
        O|.###.|#...#|#...#|#...#|#...#|#...#|.###.
        P|####.|#...#|#...#|####.|#....|#....|#....
        Q|.###.|#...#|#...#|#.#.#|#..#.|.###.|...#.
        R|####.|#...#|#...#|####.|#.#..|#..#.|#...#
        S|.###.|#...#|#....|.###.|....#|#...#|.###.
        T|#####|..#..|..#..|..#..|..#..|..#..|..#..
        U|#...#|#...#|#...#|#...#|#...#|#...#|.###.
        V|#...#|#...#|#...#|#...#|#...#|.#.#.|..#..
        W|#...#|#...#|#...#|#.#.#|#.#.#|##.##|#...#
        X|#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#
        Y|#...#|#...#|.#.#.|..#..|..#..|..#..|..#..
        Z|#####|....#|...#.|..#..|.#...|#....|#####
        0|.###.|#...#|#..##|#.#.#|##..#|#...#|.###.
        1|..#..|.##..|..#..|..#..|..#..|..#..|.###.
        2|.###.|#...#|....#|..##.|.#...|#....|#####
        3|.###.|#...#|....#|..##.|....#|#...#|.###.
        4|...#.|..##.|.#.#.|#..#.|#####|...#.|...#.
        5|#####|#....|####.|....#|....#|#...#|.###.
        6|.###.|#....|#....|####.|#...#|#...#|.###.
        7|#####|....#|...#.|..#..|.#...|.#...|.#...
        8|.###.|#...#|#...#|.###.|#...#|#...#|.###.
        9|.###.|#...#|#...#|.####|....#|....#|.###.
        SP|.....|.....|.....|.....|.....|.....|.....
        .|.....|.....|.....|.....|.....|..#..|..#..
        ,|.....|.....|.....|.....|..#..|..#..|.#...
        :|.....|..#..|..#..|.....|..#..|..#..|.....
        -|.....|.....|.....|#####|.....|.....|.....
        /|....#|...#.|...#.|..#..|.#...|.#...|#....
        (|..##.|.#...|#....|#....|#....|.#...|..##.
        )|.##..|...#.|....#|....#|....#|...#.|.##..
        !|..#..|..#..|..#..|..#..|..#..|.....|..#..
        ?|.###.|#...#|....#|..##.|..#..|.....|..#..
        """;

    private static readonly Dictionary<char, string[]> Glyphs = Build();

    /// <summary>Returns the seven rows for a character. Unknown characters use the question mark.</summary>
    public static IReadOnlyList<string> GetRows(char character)
    {
        char key = character == ' ' ? ' ' : char.ToUpperInvariant(character);
        if (!Glyphs.TryGetValue(key, out string[]? rows))
        {
            rows = Glyphs['?'];
        }

        return rows;
    }

    private static Dictionary<char, string[]> Build()
    {
        var glyphs = new Dictionary<char, string[]>();
        foreach (string rawLine in Atlas.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            string[] parts = line.Split('|');
            if (parts.Length != GlyphHeight + 1)
            {
                throw new InvalidOperationException($"Debug font row is malformed: {line}");
            }

            char key = parts[0] == "SP" ? ' ' : parts[0][0];
            var rows = new string[GlyphHeight];
            for (int index = 0; index < GlyphHeight; index++)
            {
                string row = parts[index + 1];
                if (row.Length != GlyphWidth)
                {
                    throw new InvalidOperationException($"Debug font glyph '{key}' has row '{row}'.");
                }

                rows[index] = row;
            }

            glyphs[key] = rows;
        }

        if (!glyphs.ContainsKey(' ') || !glyphs.ContainsKey('?'))
        {
            throw new InvalidOperationException("The debug font is missing space or '?'.");
        }

        return glyphs;
    }
}
