using System.Net;
using System.Net.Http.Headers;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

namespace BeadyWork.IntegrationTests.Infrastructure;

public record Upload(byte[] Bytes, string FileName = "photo.jpg", string ContentType = "image/jpeg");

public static class HtmlForms
{
    public static async Task<IHtmlDocument> DocumentAsync(this HttpResponseMessage response) =>
        new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());

    public static async Task<IHtmlDocument> GetDocumentAsync(this HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.DocumentAsync();
    }

    public static string Value(this IHtmlDocument document, string name) =>
        document.QuerySelector<IHtmlInputElement>($"input[name='{name}']")?.Value
        ?? throw new InvalidOperationException($"No input named {name}");

    public static string Text(this IHtmlDocument document, string selector) =>
        document.QuerySelector(selector)?.TextContent.Trim() ?? throw new InvalidOperationException($"Nothing matches {selector}");

    /// <summary>Loads the page, then posts its hidden fields overridden by <paramref name="values"/>.</summary>
    public static async Task<HttpResponseMessage> SubmitAsync(
        this HttpClient client, string url, Dictionary<string, string> values, Upload? photo = null, string? postTo = null)
    {
        var page = await client.GetDocumentAsync(url);
        var form = page.QuerySelector("main form") ?? throw new InvalidOperationException("No form");
        var fields = form.QuerySelectorAll<IHtmlInputElement>("input")
            .Where(i => !string.IsNullOrEmpty(i.Name) && i.Type is not ("file" or "checkbox" or "submit"))
            .ToDictionary(i => i.Name!, i => i.Value);
        foreach (var (key, value) in values)
        {
            fields[key] = value;
        }

        return await client.PostFormAsync(postTo ?? url, fields, photo);
    }

    public static Task<HttpResponseMessage> PostFormAsync(
        this HttpClient client, string url, Dictionary<string, string> fields, Upload? photo = null)
    {
        var content = new MultipartFormDataContent();
        foreach (var (key, value) in fields)
        {
            content.Add(new StringContent(value), key);
        }

        if (photo is not null)
        {
            var file = new ByteArrayContent(photo.Bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue(photo.ContentType);
            content.Add(file, "Photo", photo.FileName);
        }

        return client.PostAsync(url, content);
    }
}
