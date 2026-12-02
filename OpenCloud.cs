using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

public class CloudFile
{
    public string Name { get; set; } = "";
    public string Href { get; set; } = "";
    public long Size { get; set; }
    public string ETag { get; set; } = "";
    public DateTime LastModified { get; set; }
}

public class OpenCloud
{
    private readonly string _davUrl;
    private static readonly HttpClient _client = new HttpClient();

    public OpenCloud(string davUrl)
    {
        _davUrl = davUrl.TrimEnd('/') + "/";
        _client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
    }

    public async Task<List<CloudFile>> GetFilesAsync()
    {
        string xml = """
        <?xml version="1.0" encoding="UTF-8"?>
        <d:propfind xmlns:d="DAV:">
            <d:prop>
                <d:displayname />
                <d:getcontentlength />
                <d:getcontenttype />
                <d:getlastmodified />
                <d:getetag />
                <d:resourcetype />
            </d:prop>
        </d:propfind>
        """;

        using var request = new HttpRequestMessage(
            new HttpMethod("PROPFIND"),
            _davUrl
        );

        request.Headers.Add(
            "Depth",
            "1"
        );

        request.Headers.Add(
            "X-Requested-With",
            "XMLHttpRequest"
        );

        request.Content = new StringContent(
            xml,
            Encoding.UTF8,
            "application/xml"
        );

        using HttpResponseMessage response =
            await _client.SendAsync(request);

        response.EnsureSuccessStatusCode();

        string responseXml =
            await response.Content.ReadAsStringAsync();

        XDocument document =
            XDocument.Parse(responseXml);

        XNamespace dav = "DAV:";

        var files = new List<CloudFile>();

        foreach (XElement responseElement in
                 document.Descendants(dav + "response"))
        {
            XElement? hrefElement =
                responseElement.Element(dav + "href");

            XElement? propstatElement =
                responseElement.Element(dav + "propstat");

            XElement? propElement =
                propstatElement?.Element(dav + "prop");

            if (hrefElement == null ||
                propElement == null)
            {
                continue;
            }

            string href =
                WebUtility.UrlDecode(
                    hrefElement.Value
                );


            XElement? resourceType =
                propElement.Element(
                    dav + "resourcetype"
                );

            if (resourceType?.Element(
                    dav + "collection") != null)
            {
                continue;
            }

            XElement? nameElement =
                propElement.Element(
                    dav + "displayname"
                );

            string name =
                nameElement?.Value.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(name))
            {
                name = Path.GetFileName(
                    href.TrimEnd('/')
                );
            }


            if (!name.EndsWith(
                    ".xlsx",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }


            XElement? sizeElement =
                propElement.Element(
                    dav + "getcontentlength"
                );

            long size = 0;

            if (sizeElement != null)
            {
                long.TryParse(
                    sizeElement.Value,
                    out size
                );
            }

            XElement? etagElement =
                propElement.Element(
                    dav + "getetag"
                );

            string etag =
                etagElement?.Value.Trim() ?? "";


            XElement? modifiedElement =
                propElement.Element(
                    dav + "getlastmodified"
                );

            DateTime lastModified =
                DateTime.MinValue;

            if (modifiedElement != null)
            {
                DateTime.TryParse(
                    modifiedElement.Value,
                    out lastModified
                );
            }


            string fileUrl;

            if (href.StartsWith(
                    "http://",
                    StringComparison.OrdinalIgnoreCase) ||
                href.StartsWith(
                    "https://",
                    StringComparison.OrdinalIgnoreCase))
            {
                fileUrl = href;
            }
            else
            {
                // Build base URL from _davUrl
                var baseUri = new Uri(_davUrl);
                var baseUrl = $"{baseUri.Scheme}://{baseUri.Host}";
                fileUrl = baseUrl + (href.StartsWith("/") ? href : "/" + href);
            }

            files.Add(
                new CloudFile
                {
                    Name = name,
                    Href = fileUrl,
                    Size = size,
                    ETag = etag,
                    LastModified = lastModified
                }
            );
        }

        return files;
    }

    public async Task DownloadFileAsync(
        CloudFile file,
        string directory)
    {
        Directory.CreateDirectory(directory);

        string fileName =
            Path.GetFileName(file.Name);

        string filePath =
            Path.Combine(
                directory,
                fileName
            );

        Console.WriteLine(
            $"Скачивание: {fileName}"
        );

        try
        {
            string downloadUrl = file.Href;

            Console.WriteLine(
                $"  URL: {downloadUrl}"
            );

            using HttpResponseMessage response =
                await _client.GetAsync(
                    downloadUrl,
                    HttpCompletionOption.ResponseHeadersRead
                );

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine(
                    $"  ✗ HTTP ошибка: {(int)response.StatusCode} {response.StatusCode}"
                );

                return;
            }

            await using Stream input =
                await response.Content.ReadAsStreamAsync();

            await using FileStream output =
                new FileStream(
                    filePath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None
                );

            await input.CopyToAsync(output);

            Console.WriteLine(
                $"  ✓ Сохранён: {fileName}"
            );
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"  ✗ Ошибка: {ex.Message}"
            );
        }
    }
}