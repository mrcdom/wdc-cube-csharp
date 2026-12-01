// Generated from WdcStore.Generators/Metadata/values/AmendmentEntry.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Admin.Amend;

namespace WdcStore.Scopes.Wire;

/// <summary>How a AmendmentEntry travels, inside the scopes that hold it.</summary>
public static class AmendmentEntryWire
{
    public static void Write(ScopeWriter json, AmendmentEntry value)
    {
        json.Message("dateLabel", value.DateLabel);
        json.Text("authorLabel", value.AuthorLabel);
        json.Text("reason", value.Reason);
        json.Messages("changes", value.Changes);
    }

    public static AmendmentEntry Read(ScopeReader json) => new(
        json.Message("dateLabel"),
        json.Text("authorLabel") ?? string.Empty,
        json.Text("reason") ?? string.Empty,
        json.Messages("changes") ?? []);

    // <custom-code>
    // </custom-code>
}
