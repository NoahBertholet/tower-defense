using TowerDefense.Core.Maps;

namespace TowerDefense.Tests;

public class MapLoaderTests
{
    private static readonly string[] SimpleMap =
    {
        "S#.",
        ".#B"
    };

    [Fact]
    public void FromLines_ReadsDimensions()
    {
        Map map = MapLoader.FromLines(SimpleMap);

        Assert.Equal(2, map.Rows);
        Assert.Equal(3, map.Columns);
    }

    [Fact]
    public void FromLines_FindsSpawnAndBase()
    {
        Map map = MapLoader.FromLines(SimpleMap);

        Assert.Equal(new GridPosition(0, 0), map.Spawn);
        Assert.Equal(new GridPosition(1, 2), map.Base);
    }

    [Fact]
    public void FromLines_BuildsOrderedPath()
    {
        Map map = MapLoader.FromLines(SimpleMap);

        GridPosition[] expected = { new(0, 0), new(0, 1), new(1, 1), new(1, 2) };
        Assert.Equal(expected, map.Path);
    }

    [Fact]
    public void FromLines_Throws_WhenLinesHaveDifferentLengths()
    {
        string[] badMap = { "S#.", ".#" };

        Assert.Throws<FormatException>(() => MapLoader.FromLines(badMap));
    }

    [Fact]
    public void FromLines_Throws_UnknownSymbol()
    {
        string[] badMap = { "S#?", ".#B" };

        FormatException ex = Assert.Throws<FormatException>(() => MapLoader.FromLines(badMap));
        Assert.Contains("?", ex.Message);
    }
}