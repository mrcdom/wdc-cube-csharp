using MauiReactor;
using Wdc.Cube;
using WdcStore.I18n;
using Controls = Microsoft.Maui.Controls;

namespace WdcStore.Maui.Views;

/// <summary>The texts and the pieces the views repeat: cards, titles, chips, buttons, in the sample's tokens.</summary>
internal static class Ui
{
    // Messages is qualified: on iOS a namespace of the same name (Apple's Messages framework) would win.

    /// <summary>A fixed text of a view, in the language of the device (<see cref="MessageKeys"/>).</summary>
    public static string T(string key) => WdcStore.I18n.Messages.Current.Text(key);

    /// <summary>A message of the presentation, in the language of the device.</summary>
    public static string T(Message? message) => WdcStore.I18n.Messages.Current.Text(message);

    public static string Number(int value) => value.ToString(System.Globalization.CultureInfo.CurrentCulture);

    public static Border Card(params VisualNode?[] children) => new Border
    {
        new VStack(spacing: StoreTokens.SpaceMd) { children },
    }
    .BackgroundColor(StoreTokens.Surface)
    .Stroke(StoreTokens.Line)
    .StrokeThickness(1)
    .StrokeCornerRadius(StoreTokens.RadiusMd)
    .Padding(StoreTokens.SpaceLg);

    public static Label H2(string text) => new Label(text)
        .FontSize(StoreTokens.FontSizeLg)
        .FontAttributes(Controls.FontAttributes.Bold)
        .TextColor(StoreTokens.Fg);

    public static Label Body(string text) => new Label(text)
        .FontSize(StoreTokens.FontSizeBody)
        .TextColor(StoreTokens.Fg);

    public static Label Muted(string text) => new Label(text)
        .FontSize(StoreTokens.FontSizeMd)
        .TextColor(StoreTokens.Muted);

    public static Label Price(string text) => new Label(text)
        .FontSize(StoreTokens.FontSizeBody)
        .FontAttributes(Controls.FontAttributes.Bold)
        .TextColor(StoreTokens.Price);

    /// <summary>An error of the presentation, or nothing.</summary>
    public static Label? Error(Message? message) => message is null
        ? null
        : new Label(T(message)).FontSize(StoreTokens.FontSizeMd).TextColor(StoreTokens.Error);

    public static Border Chip(string text) => new Border
    {
        new Label(text).FontSize(StoreTokens.FontSizeXs).TextColor(StoreTokens.Primary),
    }
    .BackgroundColor(StoreTokens.PrimaryContainer)
    .StrokeThickness(0)
    .StrokeCornerRadius(StoreTokens.RadiusSm)
    .Padding(StoreTokens.SpaceSm, StoreTokens.SpaceXxs)
    .VCenter();

    /// <summary>A title with a chip beside it (a count, a date).</summary>
    public static HStack Heading(string title, string? chip) => new HStack(spacing: StoreTokens.SpaceSm)
    {
        H2(title).VCenter(),
        chip is null ? null : Chip(chip),
    };

    public static Button Primary(string text, Action onClick) => new Button(text)
        .OnClicked(onClick)
        .BackgroundColor(StoreTokens.Primary)
        .TextColor(StoreTokens.OnPrimary)
        .FontAttributes(Controls.FontAttributes.Bold)
        .CornerRadius((int)StoreTokens.RadiusSm);

    public static Button Outlined(string text, Action onClick) => new Button(text)
        .OnClicked(onClick)
        .BackgroundColor(StoreTokens.Surface)
        .TextColor(StoreTokens.Primary)
        .BorderColor(StoreTokens.Primary)
        .BorderWidth(1)
        .CornerRadius((int)StoreTokens.RadiusSm);

    /// <summary>Enables or disables a button, and shows which: the sample's colors hide the platform's disabled look.</summary>
    public static T Enabled<T>(this T button, bool enabled)
        where T : Button => button.IsEnabled(enabled).Opacity(enabled ? 1 : 0.4);

    /// <summary>A small square button (− and + of a quantity, ✕ of a line).</summary>
    public static Button Small(string text, Action onClick) => new Button(text)
        .OnClicked(onClick)
        .BackgroundColor(StoreTokens.Hover)
        .TextColor(StoreTokens.Fg)
        .Padding(0)
        .WidthRequest(40)
        .HeightRequest(40)
        .CornerRadius((int)StoreTokens.RadiusSm);

    /// <summary>A quantity between − and +.</summary>
    public static HStack QuantityPicker(int quantity, Action minus, Action plus, string automationId) => new HStack(spacing: StoreTokens.SpaceSm)
    {
        Small("−", minus),
        new Label(Number(quantity))
            .AutomationId(automationId)
            .FontAttributes(Controls.FontAttributes.Bold)
            .MinimumWidthRequest(24)
            .HorizontalTextAlignment(Microsoft.Maui.TextAlignment.Center)
            .VCenter(),
        Small("+", plus),
    };

    /// <summary>Previous, the page, next.</summary>
    public static Grid Pager(Message? page, bool hasPrevious, bool hasNext, Action previous, Action next) => new Grid("Auto", "Auto,*,Auto")
    {
        Outlined("◀ " + T(MessageKeys.CommonPrevious), previous).Enabled(hasPrevious),
        Muted(T(page)).HCenter().VCenter().GridColumn(1),
        Outlined(T(MessageKeys.CommonNext) + " ▶", next).Enabled(hasNext).GridColumn(2),
    };

    /// <summary>A product picture from the server, or nothing while it has no address.</summary>
    public static Image Picture(string? relative, double size)
    {
        var image = new Image().Aspect(Microsoft.Maui.Aspect.AspectFit).WidthRequest(size).HeightRequest(size);
        return string.IsNullOrEmpty(relative) ? image : image.Source(StoreApp.ImageAddress(relative));
    }
}
