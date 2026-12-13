using Portal.Api.Services;

namespace Portal.Tests;

public class LinkPreviewTests
{
    static readonly Uri Page = new("https://example.org/courses/intro");

    [Fact]
    public void Reads_the_open_graph_image() =>
        Assert.Equal("https://cdn.example.org/a.jpg", LinkPreview.Extract("<head><meta property=\"og:image\" content=\"https://cdn.example.org/a.jpg\"></head>", Page));

    [Fact]
    public void Handles_reversed_attributes_single_quotes_and_entities() =>
        Assert.Equal("https://cdn.example.org/a.jpg?w=1&h=2", LinkPreview.Extract("<meta content='https://cdn.example.org/a.jpg?w=1&amp;h=2' name='twitter:image'/>", Page));

    [Fact]
    public void Resolves_relative_addresses_against_the_page() =>
        Assert.Equal("https://example.org/img/cover.png", LinkPreview.Extract("<meta property=\"og:image\" content=\"/img/cover.png\">", Page));

    [Fact]
    public void Prefers_open_graph_over_twitter() =>
        Assert.Equal("https://example.org/og.png", LinkPreview.Extract("<meta name=\"twitter:image\" content=\"https://example.org/tw.png\"><meta property=\"og:image\" content=\"https://example.org/og.png\">", Page));

    [Theory]
    [InlineData("<meta property=\"og:title\" content=\"No picture here\">")]
    [InlineData("<meta property=\"og:image\" content=\"http://insecure.example.org/a.jpg\">")]
    [InlineData("")]
    public void Returns_nothing_without_a_usable_https_image(string html) => Assert.Null(LinkPreview.Extract(html, Page));
}
