using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using WdcStore.Domain.Security;

namespace WdcStore.Blazor.Infra;

/// <summary>The data protection key ring in the WdcStore database, shared by every instance of the host.</summary>
/// <remarks>
/// The keys are stored as data protection writes them, without an XML encryptor: whoever reads the table can read
/// the session storage of the browsers. Data protection calls this rarely (start, key rotation) and synchronously.
/// </remarks>
public sealed class StoreKeyRing(ISecurityStore store) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements() =>
        [.. store.Keys().GetAwaiter().GetResult().Select(xml => XElement.Parse(xml))];

    public void StoreElement(XElement element, string friendlyName)
    {
        ArgumentNullException.ThrowIfNull(element);
        store.SaveKey(friendlyName, element.ToString(SaveOptions.DisableFormatting)).GetAwaiter().GetResult();
    }
}
