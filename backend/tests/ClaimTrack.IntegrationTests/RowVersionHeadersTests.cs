using ClaimTrack.Web.Controllers;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ClaimTrack.IntegrationTests;

/// <summary>Checks how a row version is sent as an ETag and read from If-Match.</summary>
public class RowVersionHeadersTests
{
    private static readonly byte[] RowVersion = [0, 0, 0, 0, 0, 0, 0xFB, 0xFF];

    private readonly TestController _controller = new()
    {
        ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
    };

    [Fact]
    public void ETag_SentBackAsIfMatch_GivesTheSameVersion()
    {
        _controller.SetETag(RowVersion);

        var error = _controller.ReadIfMatch(_controller.Response.Headers.ETag, out var rowVersion);

        Assert.Null(error);
        Assert.Equal(RowVersion, rowVersion);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void IfMatch_Missing_Returns428(string? ifMatch)
    {
        Assert.Equal(StatusCodes.Status428PreconditionRequired, ErrorStatus(ifMatch));
    }

    [Theory]
    [InlineData("*")]
    [InlineData("AAAAAAAAB9E=")] // no quotes
    [InlineData("W/\"AAAAAAAAB9E=\"")] // weak
    [InlineData("\"AAAAAAAAB9E=\", \"AAAAAAAAB9I=\"")] // more than one
    [InlineData("\"not base64\"")]
    [InlineData("\"AQ==\"")] // too short
    [InlineData("\"AAAAAAAAAAAAAAAA\"")] // too long
    [InlineData("\"\"")]
    public void IfMatch_NotOneExactVersion_Returns400(string ifMatch)
    {
        Assert.Equal(StatusCodes.Status400BadRequest, ErrorStatus(ifMatch));
    }

    private int? ErrorStatus(string? ifMatch) =>
        Assert.IsType<ObjectResult>(_controller.ReadIfMatch(ifMatch, out _)).StatusCode;

    private sealed class TestController : ControllerBase;
}
