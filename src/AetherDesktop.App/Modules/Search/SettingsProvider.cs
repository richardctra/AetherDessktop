using System.Windows;
using AetherDesktop.Core.Search;

namespace AetherDesktop.App.Modules.Search;

public sealed class SettingsProvider : ISearchProvider
{
    private static readonly (string Key, string Page, string Terms)[] Pages =
    [
        ("Bluetooth", "bluetooth", "devices dispositivos fones"),
        ("Wifi", "network-wifi", "wifi wireless rede sem fio"),
        ("Display", "display", "monitor resolution resolução escala brilho brightness"),
        ("Sound", "sound", "volume áudio audio speakers alto-falantes microphone microfone"),
        ("Network", "network-status", "ethernet internet rede network"),
        ("Apps", "appsfeatures", "desinstalar uninstall programs programas"),
        ("Update", "windowsupdate", "atualizações atualizar"),
        ("Personal", "personalization", "personalization personalização"),
        ("Background", "personalization-background", "wallpaper papel de parede"),
        ("Mouse", "mousetouchpad", "cursor ponteiro"),
        ("Power", "powersleep", "battery bateria energia power sleep"),
        ("Privacy", "privacy", "privacy privacidade"),
        ("Language", "regionlanguage", "teclado keyboard idioma language"),
        ("Time", "dateandtime", "clock relógio hora time"),
        ("Storage", "storagesense", "disco disk storage espaço"),
        ("Notifications", "notifications", "notifications notificações"),
        ("About", "about", "sistema system computador hardware"),
        ("Taskbar", "taskbar", "taskbar barra de tarefas"),
        ("Printers", "printers", "impressora printer scanner"),
        ("Colors", "colors", "tema colors cores dark escuro")
    ];

    private SearchHit[] hits = [];
    public void Localize() => hits = Pages.Select(p => new SearchHit(ResultKind.Setting,
        (string)Application.Current.FindResource("Win" + p.Key), "ms-settings:" + p.Page, p.Terms)).ToArray();

    public Task<IReadOnlyList<SearchHit>> FindAsync(SearchQuery query, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<SearchHit>>(hits);
}
