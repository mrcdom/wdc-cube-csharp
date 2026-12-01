// Generated from WdcStore.Generators/Metadata/scopes/LoginScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using WdcStore.Scopes.Login;

namespace WdcStore.Scopes.Wire;

/// <summary>How a LoginScope travels to the client of a remote host, whose component c677cda52d14 draws it.</summary>
public sealed class LoginScopeWire : ScopeWire<LoginScope>
{
    public override string Vid => "c677cda52d14";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnEnter", FormParam.Text("p.userName"), FormParam.Secret("p.password")),
    ];

    public override LoginScope Create() => new();

    public override void Write(LoginScope scope, ScopeWriter json)
    {
        json.Text("userName", scope.UserName);
        json.Message("errorMessage", scope.ErrorMessage);
        json.Boolean("loading", scope.Loading);
    }

    public override void Read(LoginScope scope, ScopeReader json)
    {
        scope.UserName = json.Text("userName");
        scope.ErrorMessage = json.Message("errorMessage");
        scope.Loading = json.Boolean("loading") ?? false;
    }

    public override void Bind(LoginScope scope, IRemoteView view)
    {
        scope.OnEnter = (userName, password) => view.Send(1, form => form
            .Text("p.userName", userName)
            .Secret("p.password", password));
    }

    // <custom-code>
    // </custom-code>
}
