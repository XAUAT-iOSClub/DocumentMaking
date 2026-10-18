using Making.App.Services;

namespace Making.App.Tests;

[TestFixture]
public class KvJsonCodecTests
{
    [Test]
    public void Deserialize_StringValues_PreservesChineseTextAndOrder()
    {
        const string json = """
                            {
                              "ClubName": "西建大开源硬件社",
                              "EventName": "百团大战",
                              "EventDate": "2025年9月20日"
                            }
                            """;

        var values = KvJsonCodec.Deserialize(json);

        Assert.That(values.Select(pair => pair.Key), Is.EqualTo(
            new[] { "ClubName", "EventName", "EventDate" }));
        Assert.That(values[0].Value, Is.EqualTo("西建大开源硬件社"));
        Assert.That(values[1].Value, Is.EqualTo("百团大战"));
        Assert.That(values[2].Value, Is.EqualTo("2025年9月20日"));
    }

    [Test]
    public void Deserialize_ScalarValues_ConvertsToDisplayStrings()
    {
        const string json = """
                            {
                              "Count": 12,
                              "Amount": 12.50,
                              "Enabled": true,
                              "Disabled": false,
                              "Empty": null
                            }
                            """;

        var values = KvJsonCodec.Deserialize(json);

        Assert.That(values[0].Value, Is.EqualTo("12"));
        Assert.That(values[1].Value, Is.EqualTo("12.50"));
        Assert.That(values[2].Value, Is.EqualTo("true"));
        Assert.That(values[3].Value, Is.EqualTo("false"));
        Assert.That(values[4].Value, Is.Empty);
    }

    [Test]
    public void Deserialize_AllowsCommentsAndTrailingCommas()
    {
        const string json = """
                            {
                              // 模板书签名称
                              "ClubName": "开源硬件社",
                              "EventName": "百团大战",
                            }
                            """;

        var values = KvJsonCodec.Deserialize(json);

        Assert.That(values, Has.Count.EqualTo(2));
        Assert.That(values[0].Key, Is.EqualTo("ClubName"));
    }

    [Test]
    public void Deserialize_RejectsNonObjectRoot()
    {
        var exception = Assert.Throws<KvJsonException>(
            () => KvJsonCodec.Deserialize("""["ClubName"]"""));

        Assert.That(exception!.Message, Does.Contain("顶层必须是对象"));
    }

    [Test]
    public void Deserialize_RejectsNestedValues()
    {
        const string json = """
                            {
                              "Club": {
                                "Name": "开源硬件社"
                              }
                            }
                            """;

        var exception = Assert.Throws<KvJsonException>(
            () => KvJsonCodec.Deserialize(json));

        Assert.That(exception!.Message, Does.Contain("Club"));
        Assert.That(exception.Message, Does.Contain("不支持嵌套"));
    }

    [Test]
    public void Deserialize_RejectsDuplicateKeys()
    {
        const string json = """
                            {
                              "ClubName": "A",
                              "ClubName": "B"
                            }
                            """;

        var exception = Assert.Throws<KvJsonException>(
            () => KvJsonCodec.Deserialize(json));

        Assert.That(exception!.Message, Does.Contain("重复字段"));
    }

    [Test]
    public void Deserialize_RejectsEmptyObject()
    {
        var exception = Assert.Throws<KvJsonException>(
            () => KvJsonCodec.Deserialize("{}"));

        Assert.That(exception!.Message, Does.Contain("没有任何字段"));
    }

    [Test]
    public void Deserialize_RejectsInvalidJson()
    {
        var exception = Assert.Throws<KvJsonException>(
            () => KvJsonCodec.Deserialize("""{"ClubName": }"""));

        Assert.That(exception!.Message, Does.Contain("JSON 格式错误"));
    }

    [Test]
    public void Serialize_ProducesReadableJsonAndRoundTrips()
    {
        var source = new[]
        {
            new KeyValuePair<string, string>("ClubName", "开源硬件社"),
            new KeyValuePair<string, string>("Description", "包含 \"引号\" 和\n换行")
        };

        var json = KvJsonCodec.Serialize(source);

        Assert.That(json, Does.Contain("开源硬件社"));
        Assert.That(json, Does.Contain("\n"));
        Assert.That(json, Does.Contain("\\\""));

        var roundTripped = KvJsonCodec.Deserialize(json);

        Assert.That(roundTripped.Select(pair => pair.Key), Is.EqualTo(source.Select(pair => pair.Key)));
        Assert.That(roundTripped.Select(pair => pair.Value), Is.EqualTo(source.Select(pair => pair.Value)));
    }

    [Test]
    public void Serialize_RejectsDuplicateKeys()
    {
        var values = new[]
        {
            new KeyValuePair<string, string>("ClubName", "A"),
            new KeyValuePair<string, string>("ClubName", "B")
        };

        var exception = Assert.Throws<KvJsonException>(
            () => KvJsonCodec.Serialize(values));

        Assert.That(exception!.Message, Does.Contain("重复字段"));
    }

    [Test]
    public void Serialize_RejectsEmptyKey()
    {
        var values = new[]
        {
            new KeyValuePair<string, string>(" ", "A")
        };

        var exception = Assert.Throws<KvJsonException>(
            () => KvJsonCodec.Serialize(values));

        Assert.That(exception!.Message, Does.Contain("字段名不能为空"));
    }
}
