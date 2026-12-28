using AviorCrewMgt.Application.Crewing;

namespace AviorCrewMgt.Tests;

public class CrewListQueryTests
{
    [Theory]
    [InlineData(-1, 0, 25, 1)]
    [InlineData(50, 3, 50, 3)]
    [InlineData(1000, -1, 25, 1)]
    public void Normalize_limits_page_size_and_page_number(int size, int page, int expectedSize, int expectedPage)
    {
        var result = new CrewListQuery { Size = size, Page = page }.Normalize();
        Assert.Equal(expectedSize, result.Size);
        Assert.Equal(expectedPage, result.Page);
    }

    [Fact]
    public void Unrecognized_sort_and_empty_search_use_defaults()
    {
        var result = new CrewListQuery { Search = "  ", Sort = "Unknown" }.Normalize();
        Assert.Null(result.Search);
        Assert.Equal("Name", result.Sort);
    }

    [Fact]
    public void Combined_filters_survive_normalization()
    {
        var query = new CrewListQuery
        {
            Search = "  00123 ",
            Fleet = 1,
            Rank = 2,
            Principal = 3,
            Vessel = 4,
            Status = "ASSIGNED",
            Employment = "ACTIVE",
            AlertsOnly = true,
            Sort = "Alerts"
        };
        Assert.Equal(query with { Search = "00123" }, query.Normalize());
        Assert.Equal(7, query.FilterCount);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(25, 1)]
    [InlineData(26, 2)]
    public void Page_count_includes_partial_last_page(int total, int expected)
    {
        Assert.Equal(expected, new CrewListPage(new(), [], [], total).PageCount);
    }
}
