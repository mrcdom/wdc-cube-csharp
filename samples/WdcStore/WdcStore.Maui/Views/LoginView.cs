using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.I18n;
using WdcStore.Scopes.Login;
using static WdcStore.Maui.Views.Ui;
using Controls = Microsoft.Maui.Controls;

namespace WdcStore.Maui.Views;

/// <summary>
/// The sign-in. What is being typed stays in the view (the password never goes to the scope) and goes to the presenter
/// on "Sign in".
/// </summary>
public sealed class LoginView : ScopeComponent<LoginScope, LoginView.Typed>
{
    public sealed class Typed
    {
        public string? UserName { get; set; }

        public string Password { get; set; } = "";
    }

    protected override VisualNode Draw()
    {
        var userName = Local.UserName ??= Scope.UserName ?? "";
        return new Grid
        {
            new ScrollView
            {
                Card(
                    new Label("🛍").FontSize(StoreTokens.FontSizeDisplay).HCenter(),
                    new Label(T(MessageKeys.CommonAppName)).FontSize(StoreTokens.FontSizeXl)
                        .FontAttributes(Controls.FontAttributes.Bold).TextColor(StoreTokens.Fg).HCenter(),
                    Muted(T(MessageKeys.LoginSubtitle)).HCenter(),
                    Muted(T(MessageKeys.LoginUsername)),
                    new Entry()
                        .Text(userName)
                        .OnTextChanged(text => Local.UserName = text)
                        .IsEnabled(!Scope.Loading)
                        .Keyboard(Microsoft.Maui.Keyboard.Plain)
                        .AutomationId("user"),
                    Muted(T(MessageKeys.LoginPassword)),
                    new Entry()
                        .Text(Local.Password)
                        .IsPassword(true)
                        .OnTextChanged(text => Local.Password = text)
                        .OnCompleted(Enter)
                        .IsEnabled(!Scope.Loading)
                        .AutomationId("password"),
                    Error(Scope.ErrorMessage)?.HCenter(),
                    Primary(T(Scope.Loading ? MessageKeys.LoginSigningIn : MessageKeys.LoginSignIn), Enter)
                        .Enabled(!Scope.Loading)
                        .AutomationId("enter"))
                .MaximumWidthRequest(560)
                .Margin(StoreTokens.SpaceLg)
                .VCenter(),
            },
        }
        .Background(new Controls.LinearGradientBrush(
            [new Controls.GradientStop(StoreTokens.Primary, 0), new Controls.GradientStop(StoreTokens.PrimaryContainer, 1)],
            new Microsoft.Maui.Graphics.Point(0, 0), new Microsoft.Maui.Graphics.Point(0, 1)));
    }

    private void Enter() => _ = Scope.OnEnter(Local.UserName ?? "", Local.Password);
}
