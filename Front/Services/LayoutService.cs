using MudBlazor;

namespace Front.Services;

public class LayoutService
{
    private const string DARK_LIGHT_THEME = "DarkLightTheme";

    private const string PALETTE_SCHEME = "PaletteScheme";

    private const string NAV_MENU = "NavMenu";

    private readonly LocalStorageService _localStorage;
    private readonly BackService _back;
    private readonly CurrentUserService _currentUser;
    private readonly ISnackbar _snackbar;
    private readonly ILogger<LayoutService> _logger;
    private readonly SemaphoreSlim _themeSaveLock = new(1, 1);
    private bool _modeChanged;
    private bool _paletteChanged;

    public string CurrentPaletteScheme { get; private set; } = "#858791";

    public bool OpenPaletteScheme { get; set; }

    public LayoutService(LocalStorageService localStorage, BackService back, CurrentUserService currentUser,
        ISnackbar snackbar, ILogger<LayoutService> logger)
    {
        _localStorage = localStorage;
        _back = back;
        _currentUser = currentUser;
        _snackbar = snackbar;
        _logger = logger;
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
        _modeChanged = _paletteChanged = false;
        await ApplyDarkLightModeAsync();
        await ApplyPaletteSchemeAsync();
        await ApplyNavMenuAsync();
    }

    public async Task ApplySavedThemeAsync()
    {
        var ct = _currentUser.Cts.Token;
        var modeTask = _back.GetUserSetting(_currentUser.UserId, DARK_LIGHT_THEME, ct);
        var paletteTask = _back.GetUserSetting(_currentUser.UserId, PALETTE_SCHEME, ct);
        try
        {
            await Task.WhenAll(modeTask, paletteTask);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Не удалось загрузить настройки темы пользователя.");
            _snackbar.Add("Не удалось загрузить настройки темы из профиля.", Severity.Warning);
        }

        // Пока загружался профиль, пользователь уже мог выбрать новую тему или палитру.
        if (ct.IsCancellationRequested) return;
        var savedMode = modeTask.IsCompletedSuccessfully ? await modeTask : null;
        if (!_modeChanged && int.TryParse(savedMode, out var mode) &&
            Enum.IsDefined(typeof(DarkLightMode), mode) && CurrentDarkLightMode != (DarkLightMode)mode)
            await ApplyModeAsync((DarkLightMode)mode);

        var palette = paletteTask.IsCompletedSuccessfully ? await paletteTask : null;
        if (!ct.IsCancellationRequested && !_paletteChanged && palette != null &&
            _paletteSchemes.ContainsKey(palette) && CurrentPaletteScheme != palette)
            await ApplyPaletteAsync(palette);

        if (!ct.IsCancellationRequested) OnStateHasChanged();
    }

    private async Task SaveThemeSettingAsync(string type, string value)
    {
        var userId = _currentUser.UserId;
        if (userId == Guid.Empty) return;
        var ct = _currentUser.Cts.Token;
        try
        {
            await _themeSaveLock.WaitAsync(ct);
            try
            {
                await _back.AddOrUpdateUserSetting(new { userId, type, value }.JsonSerialize(), ct);
            }
            finally { _themeSaveLock.Release(); }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Не удалось сохранить настройку темы {SettingType}.", type);
            _snackbar.Add("Не удалось сохранить настройку темы в профиле.", Severity.Warning);
        }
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
        await ApplyModeAsync(Enum.IsDefined(typeof(DarkLightMode), darkLightTheme) ? (DarkLightMode)darkLightTheme : DarkLightMode.System);
    }

    private Task ApplyModeAsync(DarkLightMode mode)
    {
        CurrentDarkLightMode = mode;
        UpdateDarkModeState();
        ObserveSystemDarkModeChange = CurrentDarkLightMode == DarkLightMode.System;
        return _localStorage.SetLocalStorage(DARK_LIGHT_THEME, mode.JsonSerialize());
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
        _modeChanged = true;
        _systemDarkMode = systemMode;
        var local = ApplyModeAsync(mode);
        OnStateHasChanged();
        await Task.WhenAll(local, SaveThemeSettingAsync(DARK_LIGHT_THEME, mode.JsonSerialize()));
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
        await ApplyPaletteAsync(_paletteSchemes.ContainsKey(palette) ? palette : _paletteSchemes.First().Key);
    }

    public string[] GetPaletteSchemeNames() => [.. _paletteSchemes.Keys];

    private Task ApplyPaletteAsync(string schemeName)
    {
        _paletteSchemes[schemeName](Theme);
        CurrentPaletteScheme = schemeName;
        return Task.WhenAll(_localStorage.SetLocalStorage(PALETTE_SCHEME, schemeName),
            _localStorage.ChangeFavicon($"favicon_{schemeName.Replace("#", "")}.svg"));
    }

    public Task SetPaletteScheme(string schemeName)
    {
        if (!_paletteSchemes.ContainsKey(schemeName)) return Task.CompletedTask;
        _paletteChanged = true;
        OpenPaletteScheme = false;
        return Task.WhenAll(ApplyPaletteAsync(schemeName), SaveThemeSettingAsync(PALETTE_SCHEME, schemeName));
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
