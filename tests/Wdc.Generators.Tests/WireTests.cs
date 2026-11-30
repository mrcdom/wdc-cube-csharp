using System.Text;
using System.Text.Json;
using Wdc.Cube;
using Wdc.Cube.Remote;
using Wdc.Generators.Tests.Sample.Domain;
using Wdc.Generators.Tests.Sample.Screens;
using Wdc.Generators.Tests.Sample.Wire;

namespace Wdc.Generators.Tests;

/// <summary>The sample's wires: a scope written on the host is read back the same on the client, and actions send events.</summary>
public sealed class WireTests
{
    [Fact]
    public void AScope_ArrivesAsItWasWritten()
    {
        var first = new RowScope { Label = "first", Amount = 10 };
        var second = new RowScope { Label = "second", Amount = 20 };
        var board = new BoardScope
        {
            Title = "Board",
            Nickname = "b",
            Count = 3,
            Total = 1L << 40,
            Ratio = 0.5,
            Price = 12.34m,
            Done = true,
            Since = new DateOnly(2026, 11, 30),
            Updated = new DateTimeOffset(2026, 11, 30, 10, 20, 30, TimeSpan.FromHours(-3)),
            Color = Color.Blue,
            Notice = Message.Of("board.notice", ("count", 3), ("when", Message.Of("format.date"))),
            Tags = ["a", "b"],
            Notes = [Message.Of("note.one"), Message.Of("note.two")],
            Badge = new Badge("new", Message.Of("badge.hint"), Color.Red),
            Badges = [new Badge("x", null, Color.Red)],
            Body = second,
            Selected = first,
            Password = "never sent",
        };
        board.Rows.Add(first);
        board.Rows.Add(second);

        var (client, json) = Transfer(board);

        var arrived = Assert.IsType<BoardScope>(client);
        Assert.Equal("Board", arrived.Title);
        Assert.Equal("b", arrived.Nickname);
        Assert.Equal(3, arrived.Count);
        Assert.Equal(1L << 40, arrived.Total);
        Assert.Equal(0.5, arrived.Ratio);
        Assert.Equal(12.34m, arrived.Price);
        Assert.True(arrived.Done);
        Assert.Equal(board.Since, arrived.Since);
        Assert.Equal(board.Updated, arrived.Updated);
        Assert.Equal(Color.Blue, arrived.Color);
        Assert.Equal(board.Notice, arrived.Notice);
        Assert.Equal(["a", "b"], arrived.Tags);
        Assert.Equal(board.Notes, arrived.Notes);
        Assert.Equal(board.Badge, arrived.Badge);
        Assert.Equal(board.Badges, arrived.Badges);
        Assert.Equal(["first", "second"], arrived.Rows.Select(r => r.Label));
        Assert.Equal([10L, 20L], arrived.Rows.Select(r => r.Amount));
        Assert.Same(arrived.Rows[1], arrived.Body);
        Assert.Same(arrived.Rows[0], arrived.Selected);
        Assert.Equal(string.Empty, arrived.Password);
        Assert.DoesNotContain("never sent", json, StringComparison.Ordinal);
    }

    [Fact]
    public void WhatIsMissing_StaysOut_AndArrivesAsTheDefault()
    {
        var (client, json) = Transfer(new BoardScope { Title = "   ", Nickname = null });

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.False(root.TryGetProperty("title", out _));
        Assert.False(root.TryGetProperty("nickname", out _));
        Assert.False(root.TryGetProperty("notice", out _));
        Assert.False(root.TryGetProperty("bodyViewId", out _));
        Assert.Equal(0, root.GetProperty("count").GetInt32());
        Assert.False(root.GetProperty("done").GetBoolean());
        Assert.Equal(0, root.GetProperty("tags").GetArrayLength());
        Assert.Equal(0, root.GetProperty("rowsViewIds").GetArrayLength());

        var arrived = Assert.IsType<BoardScope>(client);
        Assert.Equal(string.Empty, arrived.Title);
        Assert.Null(arrived.Nickname);
        Assert.Null(arrived.Ratio);
        Assert.Null(arrived.Body);
        Assert.Empty(arrived.Rows);
        Assert.Empty(arrived.Badges);
    }

    [Fact]
    public async Task TheActions_SendTheirEvents_WithTheirForms()
    {
        var board = new BoardScope();
        var view = new RecordingView();
        new BoardScopeWire().Bind(board, view);

        await board.OnRefresh();
        await board.OnRename("New");
        await board.OnSignIn("ana", "secret");
        await board.OnMove(7, 2, true);

        Assert.Equal([1, 2, 3, 4], view.Sent.Select(s => s.Code));
        Assert.Empty(view.Sent[0].Form);
        Assert.Equal("New", view.Sent[1].Form["p.title"]);
        Assert.Equal("ana", view.Sent[2].Form["p.userName"]);
        Assert.Equal("ciphered:secret", view.Sent[2].Form["p.password"]);
        Assert.Equal(7L, view.Sent[3].Form["p.rowId"]);
        Assert.Equal(2, view.Sent[3].Form["p.position"]);
        Assert.Equal(true, view.Sent[3].Form["p.after"]);
    }

    [Fact]
    public void TheWireEvents_AreTheDescribedOnes()
    {
        var events = new BoardScopeWire().Events;
        Assert.Equal([1, 2, 3, 4], events.Select(e => e.Code));
        Assert.Equal(["p.userName", "p.password"], events[2].Parameters.Select(p => p.Name));
        Assert.Equal([FormKind.Text, FormKind.Secret], events[2].Parameters.Select(p => p.Kind));
    }

    // The host writes every view (the root and the views below it); the client makes a scope for each and reads it.
    private static (Scope Client, string RootJson) Transfer(Scope root)
    {
        var catalog = SampleWires.Catalog;
        var ids = new Dictionary<Scope, string>(ReferenceEqualityComparer.Instance);
        var pending = new Queue<Scope>([root]);
        var written = new List<string>();
        string IdOf(Scope scope)
        {
            if (!ids.TryGetValue(scope, out var id))
            {
                id = $"{catalog.For(scope)!.Vid}:{ids.Count}";
                ids[scope] = id;
                pending.Enqueue(scope);
            }

            return id;
        }

        IdOf(root);
        pending.Clear();
        pending.Enqueue(root);
        while (pending.TryDequeue(out var scope))
        {
            using var buffer = new MemoryStream();
            using (var json = new Utf8JsonWriter(buffer))
            {
                json.WriteStartObject();
                json.WriteString("id", ids[scope]);
                catalog.For(scope)!.Write(scope, new ScopeWriter(json, IdOf));
                json.WriteEndObject();
            }

            written.Add(Encoding.UTF8.GetString(buffer.ToArray()));
        }

        var documents = written.Select(text => JsonDocument.Parse(text)).ToList();
        var client = documents.ToDictionary(
            d => d.RootElement.GetProperty("id").GetString()!,
            d => catalog.ForVid(d.RootElement.GetProperty("id").GetString()![..12])!.Create());
        foreach (var document in documents)
        {
            var id = document.RootElement.GetProperty("id").GetString()!;
            catalog.ForVid(id[..12])!.Read(client[id], new ScopeReader(document.RootElement, v => client.GetValueOrDefault(v)));
        }

        return (client[ids[root]], written[0]);
    }

    private sealed class RecordingView : IRemoteView
    {
        public List<(int Code, IReadOnlyDictionary<string, object> Form)> Sent { get; } = [];

        public string Id => "0a0b0c0d0e01:0";

        public Task Send(int code, Action<FormWriter>? form = null)
        {
            var writer = new FormWriter(text => "ciphered:" + text);
            form?.Invoke(writer);
            Sent.Add((code, writer.Values));
            return Task.CompletedTask;
        }
    }
}
