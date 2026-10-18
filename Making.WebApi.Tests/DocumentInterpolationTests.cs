using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace Making.WebApi.Tests;

[TestFixture]
public sealed class DocumentInterpolationTests
{
    private const string DocxContentType =
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task Interpolate_WithValidTemplateAndData_ReturnsGeneratedDocument()
    {
        var jsonData = await File.ReadAllTextAsync(FixturePath("sample_values.json"));
        using var request = CreateInterpolateRequest(jsonData);

        using var response = await _client.PostAsync("/api/documents/interpolate", request);

        await AssertSuccessAsync(response);

        Assert.That(GetHeader(response, "X-Bookmark-Count"), Is.EqualTo("64"));
        Assert.That(GetHeader(response, "X-Field-Count"), Is.EqualTo("54"));
        Assert.That(GetHeader(response, "X-Replaced-Count"), Is.EqualTo("64"));
        Assert.That(GetHeader(response, "X-Missing-Field-Count"), Is.EqualTo("0"));

        var bytes = await response.Content.ReadAsByteArrayAsync();
        var documentXml = await ReadDocumentXmlAsync(bytes);

        Assert.That(documentXml, Does.Contain("西建大开源硬件社"));
        Assert.That(documentXml, Does.Contain("西安建筑科技大学"));
        Assert.That(documentXml, Does.Not.Contain("{{"));

        using var archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        Assert.That(archive.GetEntry("word/media/image1.jpeg"), Is.Not.Null);
    }

    [Test]
    public async Task Interpolate_WithJsonFile_ReturnsGeneratedDocument()
    {
        var jsonData = await File.ReadAllTextAsync(FixturePath("sample_values.json"));
        using var request = CreateInterpolateRequest(jsonData, dataFileName: "values.json");

        using var response = await _client.PostAsync("/api/documents/interpolate", request);

        await AssertSuccessAsync(response);
        Assert.That(GetHeader(response, "X-Replaced-Count"), Is.EqualTo("64"));
    }

    [Test]
    public async Task Interpolate_WithJsonUploadedAsDataField_ReturnsGeneratedDocument()
    {
        var jsonData = await File.ReadAllTextAsync(FixturePath("sample_values.json"));
        using var request = CreateInterpolateRequest(
            jsonData,
            dataFileName: "values.json",
            dataFieldName: "data");

        using var response = await _client.PostAsync("/api/documents/interpolate", request);

        await AssertSuccessAsync(response);
        Assert.That(GetHeader(response, "X-Replaced-Count"), Is.EqualTo("64"));
    }

    [Test]
    public async Task Interpolate_WithInvalidDocx_ReturnsBadRequest()
    {
        using var request = new MultipartFormDataContent();
        var invalidTemplate = new ByteArrayContent(Encoding.UTF8.GetBytes("this is not a docx file"));
        invalidTemplate.Headers.ContentType = new MediaTypeHeaderValue(DocxContentType);
        request.Add(invalidTemplate, "file", "template.docx");
        request.Add(new StringContent("""{"SchoolName":"西安建筑科技大学"}"""), "data");

        using var response = await _client.PostAsync("/api/documents/interpolate", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(problem.RootElement.GetProperty("code").GetString(), Is.EqualTo("document.invalid_template"));
    }

    [Test]
    public async Task Interpolate_WithStrictAndMissingFields_ReturnsProblemDetails()
    {
        using var request = CreateInterpolateRequest(
            """{"SchoolName":"西安建筑科技大学"}""",
            strict: true);

        using var response = await _client.PostAsync("/api/documents/interpolate", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(problem.RootElement.GetProperty("code").GetString(), Is.EqualTo("document.missing_values"));

        var missingFields = problem.RootElement
            .GetProperty("missingFields")
            .EnumerateArray()
            .Select(element => element.GetString())
            .ToList();

        Assert.That(missingFields, Does.Contain("ClubName"));
        Assert.That(missingFields, Does.Contain("EventName"));
        Assert.That(missingFields, Does.Not.Contain("SchoolName")); // SchoolName 已经提供
    }

    [Test]
    public async Task Interpolate_WithMissingFieldsAndNotStrict_StillReturnsDocument()
    {
        using var request = CreateInterpolateRequest(
            """{"SchoolName":"西安建筑科技大学"}""",
            strict: false);

        using var response = await _client.PostAsync("/api/documents/interpolate", request);

        await AssertSuccessAsync(response);
        Assert.That(GetHeader(response, "X-Replaced-Count"), Is.EqualTo("2"));
        Assert.That(GetHeader(response, "X-Missing-Field-Count"), Is.EqualTo("53"));

        var documentXml = await ReadDocumentXmlAsync(await response.Content.ReadAsByteArrayAsync());
        Assert.That(documentXml, Does.Contain("西安建筑科技大学"));
        Assert.That(documentXml, Does.Contain("{{活动名称}}")); // 未提供的字段保持原样
    }

    [Test]
    public async Task Interpolate_WithInvalidJson_ReturnsBadRequest()
    {
        using var request = CreateInterpolateRequest("""{"SchoolName":""");

        using var response = await _client.PostAsync("/api/documents/interpolate", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(problem.RootElement.GetProperty("code").GetString(), Is.EqualTo("document.invalid_data"));
    }

    [Test]
    public async Task Interpolate_WithNestedJsonValue_ReturnsBadRequest()
    {
        using var request = CreateInterpolateRequest("""{"SchoolName":{"value":"西安建筑科技大学"}}""");

        using var response = await _client.PostAsync("/api/documents/interpolate", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(problem.RootElement.GetProperty("code").GetString(), Is.EqualTo("document.invalid_data"));
    }

    [Test]
    public async Task Interpolate_WithUnsupportedExtension_ReturnsUnsupportedMediaType()
    {
        using var request = CreateInterpolateRequest(
            """{"SchoolName":"西安建筑科技大学"}""",
            templateFileName: "template.doc");

        using var response = await _client.PostAsync("/api/documents/interpolate", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.UnsupportedMediaType));

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(problem.RootElement.GetProperty("code").GetString(), Is.EqualTo("document.unsupported_type"));
    }

    [TestCase(true, 54)]
    [TestCase(false, 64)]
    public async Task GetBookmarks_ReturnsExpectedFields(bool trimNumber, int expectedFieldCount)
    {
        using var request = CreateInspectRequest(trimNumber);

        using var response = await _client.PostAsync("/api/documents/bookmarks", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = payload.RootElement;

        Assert.That(root.GetProperty("trimNumber").GetBoolean(), Is.EqualTo(trimNumber));
        Assert.That(root.GetProperty("bookmarkCount").GetInt32(), Is.EqualTo(64));
        Assert.That(root.GetProperty("fieldCount").GetInt32(), Is.EqualTo(expectedFieldCount));

        var bookmarks = root.GetProperty("bookmarks")
            .EnumerateArray()
            .Select(element => element.GetString())
            .ToList();
        var fields = root.GetProperty("fields")
            .EnumerateArray()
            .Select(element => element.GetString())
            .ToList();

        Assert.That(bookmarks, Does.Contain("ClubName2"));
        Assert.That(bookmarks, Has.Count.EqualTo(64));
        Assert.That(fields, Has.Count.EqualTo(expectedFieldCount));

        if (trimNumber)
        {
            Assert.That(fields, Does.Contain("ClubName"));
            Assert.That(fields, Does.Not.Contain("ClubName2"));
        }
        else
        {
            Assert.That(fields, Does.Contain("ClubName2"));
        }
    }

    private static MultipartFormDataContent CreateInterpolateRequest(
        string jsonData,
        string? dataFileName = null,
        string dataFieldName = "dataFile",
        string templateFileName = "template.docx",
        bool trimNumber = true,
        bool strict = false)
    {
        var content = CreateTemplateContent(templateFileName);

        var jsonContent = new StringContent(jsonData, Encoding.UTF8, "application/json");

        if (dataFileName is null)
        {
            content.Add(jsonContent, "data");
        }
        else
        {
            content.Add(jsonContent, dataFieldName, dataFileName);
        }

        content.Add(new StringContent(trimNumber ? "true" : "false"), "trimNumber");
        content.Add(new StringContent(strict ? "true" : "false"), "strict");

        return content;
    }

    private static MultipartFormDataContent CreateInspectRequest(bool trimNumber)
    {
        var content = CreateTemplateContent("template.docx");
        content.Add(new StringContent(trimNumber ? "true" : "false"), "trimNumber");

        return content;
    }

    private static MultipartFormDataContent CreateTemplateContent(string templateFileName)
    {
        var templateBytes = File.ReadAllBytes(FixturePath("template.docx"));
        var templateContent = new ByteArrayContent(templateBytes);
        templateContent.Headers.ContentType = new MediaTypeHeaderValue(DocxContentType);

        var content = new MultipartFormDataContent();
        content.Add(templateContent, "file", templateFileName);

        return content;
    }

    private static string FixturePath(string fileName)
    {
        return Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName);
    }

    private static string GetHeader(HttpResponseMessage response, string name)
    {
        Assert.That(
            response.Headers.TryGetValues(name, out var values),
            Is.True,
            $"响应中缺少 {name} 头。");

        return values!.Single();
    }

    private static async Task AssertSuccessAsync(HttpResponseMessage response)
    {
        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.OK),
            responseBody);

        Assert.That(
            response.Content.Headers.ContentType?.MediaType,
            Is.EqualTo(DocxContentType));
    }

    private static async Task<string> ReadDocumentXmlAsync(byte[] documentBytes)
    {
        using var archive = new ZipArchive(new MemoryStream(documentBytes), ZipArchiveMode.Read);
        var documentEntry = archive.GetEntry("word/document.xml");

        Assert.That(documentEntry, Is.Not.Null);

        await using var stream = documentEntry!.Open();
        using var reader = new StreamReader(stream, Encoding.UTF8);

        return await reader.ReadToEndAsync();
    }
}
