using System.Runtime.InteropServices.JavaScript;

namespace ClearMeasure.Bootcamp.UI.Uno.Services;

/// <summary>Thin JSImport bridge for browser APIs unavailable directly on Skia-WASM.</summary>
public static partial class BrowserInterop
{
    /// <summary>Returns <c>window.location.origin</c>.</summary>
    [JSImport("globalThis.unoWorkOrders.getOrigin")]
    public static partial string GetOrigin();

    /// <summary>Returns <c>window.location.pathname + window.location.search</c>.</summary>
    [JSImport("globalThis.unoWorkOrders.getRelativeUrl")]
    public static partial string GetRelativeUrl();

    /// <summary>Updates browser history URL without reloading the page.</summary>
    [JSImport("globalThis.unoWorkOrders.setUrl")]
    public static partial void SetUrl(string url, bool replace);

    /// <summary>Sets <c>document.title</c>.</summary>
    [JSImport("globalThis.unoWorkOrders.setTitle")]
    public static partial void SetTitle(string title);

    /// <summary>Reads a key from browser <c>localStorage</c>.</summary>
    [JSImport("globalThis.unoWorkOrders.getStorage")]
    public static partial string? GetStorage(string key);

    /// <summary>Writes a key to browser <c>localStorage</c>.</summary>
    [JSImport("globalThis.unoWorkOrders.setStorage")]
    public static partial void SetStorage(string key, string value);

    /// <summary>Removes a key from browser <c>localStorage</c>.</summary>
    [JSImport("globalThis.unoWorkOrders.removeStorage")]
    public static partial void RemoveStorage(string key);

    /// <summary>Returns the browser's preferred BCP-47 culture tag.</summary>
    [JSImport("globalThis.unoWorkOrders.getCulture")]
    public static partial string GetCulture();

    /// <summary>Copies text to the browser clipboard.</summary>
    [JSImport("globalThis.unoWorkOrders.copyText")]
    public static partial void CopyText(string text);

    /// <summary>Opens the browser print dialog.</summary>
    [JSImport("globalThis.unoWorkOrders.printPage")]
    public static partial void PrintPage();

    /// <summary>Downloads a CSV file in the browser.</summary>
    [JSImport("globalThis.unoWorkOrders.downloadCsv")]
    public static partial void DownloadCsv(string fileName, string content);

    /// <summary>Speaks text via the browser Web Speech Synthesis API.</summary>
    [JSImport("globalThis.unoWorkOrders.speakText")]
    public static partial void SpeakText(string text, string lang);

    /// <summary>Activates Uno's semantic DOM tree for Playwright and screen readers.</summary>
    [JSImport("globalThis.unoWorkOrders.enableAccessibility")]
    public static partial void EnableAccessibility();
}
