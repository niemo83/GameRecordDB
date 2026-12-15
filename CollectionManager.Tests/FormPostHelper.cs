using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace CollectionManager.Tests;

internal static partial class FormPostHelper
{
    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex AntiForgeryTokenRegex();

    public static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();
        var match = AntiForgeryTokenRegex().Match(html);
        Assert.True(match.Success, $"Expected an anti-forgery token in GET {path}.");
        return match.Groups[1].Value;
    }

    public static async Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        string path,
        string token,
        params (string Key, string Value)[] fields)
    {
        var values = fields.ToDictionary(field => field.Key, field => field.Value);
        values["__RequestVerificationToken"] = token;
        return await client.PostAsync(path, new FormUrlEncodedContent(values));
    }
}
