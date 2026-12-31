using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace ClaimTrack.Web.Controllers;

/// <summary>Sends a record's row version as an ETag header and reads it back from If-Match.</summary>
public static class RowVersionHeaders
{
    private const int RowVersionLength = 8;

    /// <summary>Adds the ETag header that the client sends back as If-Match to edit or delete the record.</summary>
    /// <param name="controller">The controller handling the request.</param>
    /// <param name="rowVersion">The record's current version.</param>
    public static void SetETag(this ControllerBase controller, byte[] rowVersion)
    {
        controller.Response.Headers.ETag = $"\"{Convert.ToBase64String(rowVersion)}\"";
    }

    /// <summary>Reads the row version from an If-Match header.</summary>
    /// <param name="controller">The controller handling the request.</param>
    /// <param name="ifMatch">The header's value, or null if it was not sent.</param>
    /// <param name="rowVersion">The version, or an empty array if the header can't be used.</param>
    /// <returns>Null if the version was read; otherwise the 428 or 400 response to return.</returns>
    public static ActionResult? ReadIfMatch(this ControllerBase controller, string? ifMatch, out byte[] rowVersion)
    {
        rowVersion = [];

        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            return controller.Problem(
                detail: "Send the record's ETag in the If-Match header.",
                statusCode: StatusCodes.Status428PreconditionRequired);
        }

        // Only one exact version is accepted. "*" would match any version and skip the check.
        if (!TryParse(ifMatch, out rowVersion))
        {
            return controller.Problem(
                detail: "If-Match must be the ETag from when the record was opened, including the quotes.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return null;
    }

    private static bool TryParse(string ifMatch, out byte[] rowVersion)
    {
        rowVersion = [];

        if (!EntityTagHeaderValue.TryParse(ifMatch, out var etag) || etag.IsWeak || etag.Tag.Length < 2)
        {
            return false;
        }

        var buffer = new byte[RowVersionLength];

        if (!Convert.TryFromBase64String(etag.Tag.ToString().Trim('"'), buffer, out var length) || length != RowVersionLength)
        {
            return false;
        }

        rowVersion = buffer;
        return true;
    }
}
