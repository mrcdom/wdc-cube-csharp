// Generated from Metadata/scopes/BoardScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using Wdc.Generators.Tests.Sample.Domain;
using Wdc.Generators.Tests.Sample.Screens;

namespace Wdc.Generators.Tests.Sample.Wire;

/// <summary>How a BoardScope travels to the client of a remote host, whose component 0a0b0c0d0e01 draws it.</summary>
public sealed class BoardScopeWire : ScopeWire<BoardScope>
{
    public override string Vid => "0a0b0c0d0e01";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnRefresh"),
        new(2, "OnRename", FormParam.Text("p.title")),
        new(3, "OnSignIn", FormParam.Text("p.userName"), FormParam.Secret("p.password")),
        new(4, "OnMove", FormParam.Int64("p.rowId"), FormParam.Int32("p.position"), FormParam.Boolean("p.after")),
    ];

    public override BoardScope Create() => new();

    public override void Write(BoardScope scope, ScopeWriter json)
    {
        json.Text("title", scope.Title);
        json.Text("nickname", scope.Nickname);
        json.Int32("count", scope.Count);
        json.Int64("total", scope.Total);
        json.Double("ratio", scope.Ratio);
        json.Decimal("price", scope.Price);
        json.Boolean("done", scope.Done);
        json.Date("since", scope.Since);
        json.Instant("updated", scope.Updated);
        json.Enum<Color>("color", scope.Color);
        json.Message("notice", scope.Notice);
        json.Texts("tags", scope.Tags);
        json.Messages("notes", scope.Notes);
        json.Value("badge", scope.Badge, BadgeWire.Write);
        json.Values("badges", scope.Badges, BadgeWire.Write);
        json.View("body", scope.Body);
        json.View("selected", scope.Selected);
        json.Views("rows", scope.Rows);
    }

    public override void Read(BoardScope scope, ScopeReader json)
    {
        scope.Title = json.Text("title") ?? string.Empty;
        scope.Nickname = json.Text("nickname");
        scope.Count = json.Int32("count") ?? 0;
        scope.Total = json.Int64("total") ?? 0;
        scope.Ratio = json.Double("ratio");
        scope.Price = json.Decimal("price") ?? 0;
        scope.Done = json.Boolean("done") ?? false;
        scope.Since = json.Date("since");
        scope.Updated = json.Instant("updated");
        scope.Color = json.Enum<Color>("color") ?? default;
        scope.Notice = json.Message("notice");
        scope.Tags = json.Texts("tags") ?? [];
        scope.Notes = json.Messages("notes") ?? [];
        scope.Badge = json.Value("badge", BadgeWire.Read);
        scope.Badges = json.Values("badges", BadgeWire.Read) ?? [];
        scope.Body = json.View<Scope>("body");
        scope.Selected = json.View<RowScope>("selected");
        scope.Rows.Assign(json.Views<RowScope>("rows") ?? []);
    }

    public override void Bind(BoardScope scope, IRemoteView view)
    {
        scope.OnRefresh = () => view.Send(1);
        scope.OnRename = title => view.Send(2, form => form.Text("p.title", title));
        scope.OnSignIn = (userName, password) => view.Send(3, form => form
            .Text("p.userName", userName)
            .Secret("p.password", password));
        scope.OnMove = (rowId, position, after) => view.Send(4, form => form
            .Int64("p.rowId", rowId)
            .Int32("p.position", position)
            .Boolean("p.after", after));
    }

    // <custom-code>
    // </custom-code>
}
