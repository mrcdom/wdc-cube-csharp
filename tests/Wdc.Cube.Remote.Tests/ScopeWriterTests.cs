using System.Text;
using System.Text.Json;

namespace Wdc.Cube.Remote.Tests;

/// <summary>The rules of the wire for each field, as the Kotlin host writes them.</summary>
public sealed class ScopeWriterTests
{
    [Fact]
    public void MissingValues_StayOut_AndListsAlwaysGo()
    {
        var json = Write(w => w
            .Text("blank", "  ")
            .Text("none", null)
            .Int32("count", null)
            .Message("message", null)
            .View("child", null)
            .Views<Scope>("rows", [])
            .Texts("tags", [])
            .Boolean("done", false)
            .Int32("zero", 0));

        Assert.Equal("""{"rowsViewIds":[],"tags":[],"done":false,"zero":0}""", json);
    }

    [Fact]
    public void ChildScopes_GoAsTheIdsOfTheirViews()
    {
        var first = new TestScope();
        var second = new TestScope();
        var ids = new Dictionary<Scope, string>(ReferenceEqualityComparer.Instance) { [first] = "c0ffee000002:1", [second] = "c0ffee000002:2" };

        var json = Write(w => w.View("content", first).Views("rows", [first, second]), s => ids[s]);

        Assert.Equal("""{"contentViewId":"c0ffee000002:1","rowsViewIds":["c0ffee000002:1","c0ffee000002:2"]}""", json);
    }

    [Fact]
    public void AMessage_GoesWithItsArguments_AndReadsBackEqual()
    {
        var message = Message.Of("cart.total", ("amount", "10.00"), ("when", Message.Of("format.date", ("value", "2026-11-30"))));

        var json = Write(w => w.Message("total", message).Messages("notes", [Message.Of("a")]));

        Assert.Equal("""{"total":{"key":"cart.total","args":{"amount":"10.00","when":{"key":"format.date","args":{"value":"2026-11-30"}}}},"notes":[{"key":"a"}]}""", json);
        var reader = Read(json);
        Assert.Equal(message, reader.Message("total"));
        Assert.Equal([Message.Of("a")], reader.Messages("notes"));
    }

    [Fact]
    public void WhatIsMissingOrOfAnotherType_ReadsAsNull()
    {
        var reader = Read("""{"count":"3","flag":1,"text":5,"color":"Purple","when":"yesterday"}""");

        Assert.Null(reader.Int32("count"));
        Assert.Null(reader.Int32("absent"));
        Assert.Null(reader.Boolean("flag"));
        Assert.Null(reader.Text("text"));
        Assert.Null(reader.Enum<DayOfWeek>("color"));
        Assert.Null(reader.Instant("when"));
        Assert.Null(reader.Views<Scope>("rows"));
    }

    [Fact]
    public void Numbers_KeepTheirPrecision()
    {
        var reader = Read(Write(w => w.Int64("big", long.MaxValue).Decimal("price", 1234567.89m).Double("ratio", 0.1)));

        Assert.Equal(long.MaxValue, reader.Int64("big"));
        Assert.Equal(1234567.89m, reader.Decimal("price"));
        Assert.Equal(0.1, reader.Double("ratio"));
    }

    private static string Write(Action<ScopeWriter> write, Func<Scope, string>? viewIdOf = null)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            write(new ScopeWriter(json, viewIdOf ?? (_ => "?")));
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private static ScopeReader Read(string json) => new(JsonDocument.Parse(json).RootElement, _ => null);

    private sealed class TestScope : Scope;
}
