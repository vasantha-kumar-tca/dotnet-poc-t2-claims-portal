using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ClaimTrack.Web;

/// <summary>Makes errors about unreadable JSON name the field, like every other validation error.</summary>
public static class InvalidJsonErrors
{
    /// <summary>
    /// Replaces the JSON reader's errors. By default they use a key such as "$.serviceDate", show .NET type names,
    /// and add an error saying that the request itself is missing.
    /// </summary>
    /// <param name="modelState">The errors for the request. Other errors are left as they are.</param>
    /// <param name="bodyParameter">The name of the action's body parameter, or null if it has none.</param>
    public static void Simplify(ModelStateDictionary modelState, string? bodyParameter)
    {
        var jsonKeys = modelState.Keys.Where(key => key.StartsWith('$')).ToList();

        if (jsonKeys.Count == 0)
        {
            return;
        }

        if (bodyParameter is not null)
        {
            modelState.Remove(bodyParameter);
        }

        foreach (var key in jsonKeys)
        {
            modelState.Remove(key);

            // "$" alone means the problem isn't in one field.
            var field = key.TrimStart('$', '.');

            if (field.Length == 0)
            {
                modelState.AddModelError(string.Empty, "The request body is not valid JSON.");
            }
            else
            {
                modelState.AddModelError(char.ToUpperInvariant(field[0]) + field[1..], "The value is not valid.");
            }
        }
    }
}
