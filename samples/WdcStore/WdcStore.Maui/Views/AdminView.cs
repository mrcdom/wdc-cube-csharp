using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.I18n;
using WdcStore.Scopes.Home.Admin;
using static WdcStore.Maui.Views.Ui;
using Controls = Microsoft.Maui.Controls;

namespace WdcStore.Maui.Views;

/// <summary>
/// The purchases of every customer, filtered by name, a page at a time; or, over it, the purchase being corrected.
/// </summary>
public sealed class AdminView : ScopeComponent<AdminScope, AdminView.Filter>
{
    /// <summary>
    /// The name being typed, sent on "Filter". When the filter in force changes (from the address too), the box shows it.
    /// </summary>
    public sealed class Filter
    {
        public string? Shown { get; set; }

        public string Typed { get; set; } = "";
    }

    protected override VisualNode Draw()
    {
        if (Scope.Content is not null)
        {
            return Slot(Scope.Content)!;
        }

        if (Local.Shown != Scope.CustomerFilter)
        {
            Local.Shown = Scope.CustomerFilter;
            Local.Typed = Scope.CustomerFilter;
        }

        return Card(
            Heading(T(MessageKeys.AdminTitle), Scope.CountLabel is null ? null : T(Scope.CountLabel)),
            new Grid("Auto", "*,Auto")
            {
                new Entry()
                    .Text(Local.Typed)
                    .Placeholder(T(MessageKeys.AdminCustomerName))
                    .OnTextChanged(text => Local.Typed = text)
                    .OnCompleted(Apply)
                    .AutomationId("customer"),
                Outlined(T(MessageKeys.AdminFilter), Apply).GridColumn(1),
            }
            .ColumnSpacing(StoreTokens.SpaceSm),
            Scope.Purchases.Count == 0 ? Muted(T(MessageKeys.AdminEmpty)) : null,
            new VStack(spacing: StoreTokens.SpaceSm)
            {
                Scope.Purchases.Select(Row),
            },
            Pager(Scope.PageLabel, Scope.HasPrevious, Scope.HasNext, () => _ = Scope.OnPrevious(), () => _ = Scope.OnNext()),
            Outlined(T(MessageKeys.CommonBack), () => _ = Scope.OnBack()).HEnd());
    }

    private void Apply() => _ = Scope.OnFilter(Local.Typed);

    private Border Row(AdminPurchaseRow row) => new Border
    {
        new Grid("Auto,Auto", "*,Auto")
        {
            new HStack(spacing: StoreTokens.SpaceSm)
            {
                Muted(T(row.NumberLabel)),
                Body(row.CustomerLabel).FontAttributes(Controls.FontAttributes.Bold),
                row.Corrected ? Chip(T(MessageKeys.AdminCorrected)) : null,
            },
            Muted(T(row.DateLabel)).GridColumn(1),
            Muted(row.ItemsLabel).MaxLines(1).LineBreakMode(Microsoft.Maui.LineBreakMode.TailTruncation).GridRow(1),
            Price(row.TotalLabel).GridRow(1).GridColumn(1),
        }
        .ColumnSpacing(StoreTokens.SpaceSm),
    }
    .Padding(StoreTokens.SpaceMd, StoreTokens.SpaceSm)
    .BackgroundColor(StoreTokens.Surface)
    .Stroke(StoreTokens.Line)
    .StrokeCornerRadius(StoreTokens.RadiusSm)
    .AutomationId($"admin-purchase-{row.Id}")
    .OnTapped(() => _ = Scope.OnOpenPurchase(row.Id));
}
