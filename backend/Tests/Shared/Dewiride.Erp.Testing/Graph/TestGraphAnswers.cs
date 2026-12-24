using System.Net;
using System.Text;
using System.Text.Json;

namespace Dewiride.Erp.Testing.Graph;

internal static class TestGraphAnswers
{
    public static HttpResponseMessage Error(HttpStatusCode status, string code) =>
        Json(status, new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["error"] = new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = code, ["message"] = $"The test host's Microsoft Graph answered {code}." },
        });

    public static HttpResponseMessage Json(HttpStatusCode status, Dictionary<string, object?> body) =>
        new(status) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
}
