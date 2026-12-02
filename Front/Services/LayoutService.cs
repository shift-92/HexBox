using MudBlazor;

namespace Front.Services;

public class LayoutService
{
    private const string DARK_LIGHT_THEME = "DarkLightTheme";

    private const string PALETTE_SCHEME = "PaletteScheme";

    private const string NAV_MENU = "NavMenu";

    private readonly LocalStorageService _localStorage;

    public string CurrentPaletteScheme { get; private set; } = "#858791";

    public bool OpenPaletteScheme { get; set; }

    public LayoutService(LocalStorageService localStorage)
    {
        _localStorage = localStorage;
        if (_paletteSchemes.TryGetValue(CurrentPaletteScheme, out var action)) action(Theme);
        else _paletteSchemes.First().Value(Theme);
    }

    private bool _systemDarkMode;

    public DarkLightMode CurrentDarkLightMode { get; private set; }

    public bool IsDarkMode { get; private set; }

    public bool ObserveSystemDarkModeChange { get; private set; }

    public MudTheme Theme { get; private set; } = new();

    public bool CurrentNavMenu { get; private set; }

    public event EventHandler? StateHasChanged;

    private void OnStateHasChanged() => StateHasChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Задает стартовые настройки
    /// </summary>
    public async Task ApplyStartAsync()
    {
        await ApplyDarkLightModeAsync();
        await ApplyPaletteSchemeAsync();
        await ApplyNavMenuAsync();
    }

    /// <summary>
    /// Обновить тему
    /// </summary>
    public void UpdateDarkModeState(bool? systemMode = null)
    {
        if (systemMode.HasValue)
            _systemDarkMode = systemMode.Value;

        IsDarkMode = CurrentDarkLightMode switch
        {
            DarkLightMode.Dark => true,
            DarkLightMode.Light => false,
            _ => _systemDarkMode,
        };
    }

    /// <summary>
    /// При запуске устанавливает тему
    /// </summary>
    private async Task ApplyDarkLightModeAsync()
    {
        var darkLightTheme = (await _localStorage.GetLocalStorage(DARK_LIGHT_THEME)).JsonDeserialize(1);
        CurrentDarkLightMode = Enum.IsDefined(typeof(DarkLightMode), darkLightTheme) ? (DarkLightMode)darkLightTheme : DarkLightMode.System;
        await _localStorage.SetLocalStorage(DARK_LIGHT_THEME, CurrentDarkLightMode.JsonSerialize());
        UpdateDarkModeState();
        ObserveSystemDarkModeChange = CurrentDarkLightMode == DarkLightMode.System;
    }

    /// <summary>
    /// Мониторит системную тему
    /// </summary>
    public Task OnSystemModeChangedAsync(bool isSystemDarkMode)
    {
        _systemDarkMode = isSystemDarkMode;
        UpdateDarkModeState();
        OnStateHasChanged();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Переключает темы вручную
    /// </summary>
    public async Task ChangeDarkLightModeAsync(DarkLightMode mode, bool systemMode)
    {
        CurrentDarkLightMode = mode;
        ObserveSystemDarkModeChange = CurrentDarkLightMode == DarkLightMode.System;
        UpdateDarkModeState(systemMode);
        await _localStorage.SetLocalStorage(DARK_LIGHT_THEME, CurrentDarkLightMode.JsonSerialize());
        OnStateHasChanged();
    }

    public string DarkLightModeButtonIcon(DarkLightMode mode) => mode switch
    {
        DarkLightMode.System => Icons.Material.Rounded.AutoMode,
        DarkLightMode.Dark => Icons.Material.Outlined.DarkMode,
        _ => Icons.Material.Filled.LightMode
    };

    public string DarkLightModeButtonText(DarkLightMode mode) => mode switch
    {
        DarkLightMode.System => "Системная",
        DarkLightMode.Dark => "Темная",
        _ => "Светлая"
    };

    public enum DarkLightMode
    {
        System = 0,
        Light = 1,
        Dark = 2
    }

    /// <summary>
    /// При запуске устанавливает цветовую схему
    /// </summary>
    private async Task ApplyPaletteSchemeAsync()
    {
        var palette = await _localStorage.GetLocalStorage(PALETTE_SCHEME) ?? string.Empty;
        if (_paletteSchemes.TryGetValue(palette, out var action))
        {
            CurrentPaletteScheme = palette;
            action(Theme);
            await _localStorage.ChangeFavicon($"favicon_{CurrentPaletteScheme.Replace("#", "")}.svg");
        }
        else
        {
            CurrentPaletteScheme = _paletteSchemes.First().Key;
            _paletteSchemes[CurrentPaletteScheme](Theme);
            await _localStorage.SetLocalStorage(PALETTE_SCHEME, CurrentPaletteScheme);
            await _localStorage.ChangeFavicon($"favicon_{CurrentPaletteScheme.Replace("#", "")}.svg");
        }
    }

    public string[] GetPaletteSchemeNames() => [.. _paletteSchemes.Keys];

    public async Task SetPaletteScheme(string schemeName)
    {
        if (_paletteSchemes.TryGetValue(schemeName, out var palette))
        {
            palette(Theme);
            CurrentPaletteScheme = schemeName;
            await _localStorage.SetLocalStorage(PALETTE_SCHEME, CurrentPaletteScheme);
            await _localStorage.ChangeFavicon($"favicon_{CurrentPaletteScheme.Replace("#", "")}.svg");
            OpenPaletteScheme = false;
        }
    }

    /// <summary>
    /// При запуске устанавливает меню
    /// </summary>
    private async Task ApplyNavMenuAsync()
    {
        var nav = await _localStorage.GetLocalStorage(NAV_MENU) ?? string.Empty;
        CurrentNavMenu = bool.TryParse(nav, out var navMenu) && navMenu;
        await _localStorage.SetLocalStorage(NAV_MENU, CurrentNavMenu.ToString());
    }

    public async Task SetNavMenu(bool nav)
    {
        CurrentNavMenu = nav;
        await _localStorage.SetLocalStorage(NAV_MENU, CurrentNavMenu.ToString());
    }

    private static void SetPaletteScheme(MudTheme theme, string main, string darken, string lighten)
    {
        // Dark
        theme.PaletteDark.Background = "rgba(50, 51, 61, 1)";
        theme.PaletteDark.AppbarBackground = "rgba(50, 51, 61, 1)";
        theme.PaletteDark.AppbarText = "#000";
        theme.PaletteDark.Primary = $"rgba({main}, 1)";
        theme.PaletteDark.PrimaryDarken = $"rgba({darken}, 1)";
        theme.PaletteDark.PrimaryLighten = $"rgba({lighten}, 1)";

        // Light
        theme.PaletteLight.Background = "rgba(236, 239, 241, 1)";
        theme.PaletteLight.AppbarBackground = "rgba(236, 239, 241, 1)";
        theme.PaletteLight.AppbarText = "#fff";
        theme.PaletteLight.Primary = $"rgba({main}, 1)";
        theme.PaletteLight.PrimaryDarken = $"rgba({darken}, 1)";
        theme.PaletteLight.PrimaryLighten = $"rgba({lighten}, 1)";
        theme.PaletteLight.PrimaryContrastText = "rgba(15, 24, 10, 1)";
    }

    private readonly Dictionary<string, Action<MudTheme>> _paletteSchemes = new()
    {
        { "#858791", theme => SetPaletteScheme(theme, "133, 135, 145", "108, 110, 120", "162, 164, 171") },
        { "#0989c2", theme => SetPaletteScheme(theme, "9, 137, 194", "7, 104, 145", "12, 173, 242") },
        { "#c7e0b8", theme => SetPaletteScheme(theme, "142, 194, 112", "91, 143, 61", "171, 209, 148") },
    };
}