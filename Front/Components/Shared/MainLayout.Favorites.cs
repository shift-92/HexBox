using System.Net;
using System.Text.Json;
using Common.Models.User;
using Front.Components.Dialogs;
using Front.Models;
using Front.Services;
using Front.UniversalTables.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace Front.Components.Shared;

public partial class MainLayout
{
    [Inject] private BackService _back { get; set; } = default!;
    [Inject] private EventHubService _events { get; set; } = default!;
    [Inject] private ISnackbar _snackbar { get; set; } = default!;

    private FavoritePage[] _favorites = [];
    private DotNetObjectReference<MainLayout>? _fragmentReceiver;
    private IJSObjectReference? _fragmentListener;
    private string? _location;
    private FavoriteNavigation _menu = default!;
    private bool _favoritesLoaded;
    private bool _disposed;
    private int _loadVersion;
    private string FavoriteButtonLabel => _menu.SavedPage is null ? "Добавить в избранное" : "Редактировать избранное";
    private sealed record BrowserPage(string Url, string Title);

    [JSInvokable]
    public void FavoriteFragmentChanged(string address)
    {
        if (_disposed || _location == address || !Uri.TryCreate(address, UriKind.Absolute, out var uri) ||
            uri.GetLeftPart(UriPartial.Query) != new Uri(_navigation.Uri).GetLeftPart(UriPartial.Query)) return;
        _location = address;
        RefreshNavigation(selectGroup: true);
        StateHasChanged();
    }

    private void RefreshNavigation(bool selectGroup = false)
    {
        var previous = _menu;
        _menu = new(_location ?? _navigation.Uri, _favorites, _currentUser.MenuItems);
        if (selectGroup || previous?.ActivePage?.Id != _menu.ActivePage?.Id ||
            previous?.Group is { } group && _typeMenu == group.Name && _menu.Group is null)
            _typeMenu = _menu.Menu.FirstOrDefault(item => item.Childs.Any(_menu.IsActive))?.Name ?? string.Empty;
    }

    private async Task InitializeFavoritesAsync()
    {
        _events.LayoutInvalidated += FavoritesInvalidated;
        _fragmentReceiver = DotNetObjectReference.Create(this);
        _fragmentListener = await _js.InvokeAsync<IJSObjectReference>("watchFavoriteFragment", _fragmentReceiver);
        await LoadFavorites();
    }

    private void FavoritesInvalidated(TableLayoutKey? key)
    {
        if (key is null || key.Value == new TableLayoutKey(FavoritePage.SettingType, _currentUser.UserId))
            _ = InvokeAsync(LoadFavorites);
    }

    private async Task LoadFavorites()
    {
        if (_disposed) return;
        var version = ++_loadVersion;
        var ct = _currentUser.Cts.Token;
        try
        {
            var json = await _back.GetUserSetting(_currentUser.UserId, FavoritePage.SettingType, ct);
            if (version != _loadVersion || ct.IsCancellationRequested) return;
            var pages = string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<FavoritePage[]>(json) ?? [];
            if (pages.Any(p => p is null || !FavoritePage.IsLocalUrl(p.Url) || string.IsNullOrEmpty(p.Icon)))
                throw new JsonException();
            _favoritesLoaded = true;
            if (_favorites.SequenceEqual(pages)) return;
            var removedActive = _menu.ActivePage is { } active && !pages.Any(p => p.Id == active.Id);
            _favorites = pages;
            RefreshNavigation();
            if (removedActive) _navigation.NavigateTo(_menu.Url, replace: true);
            StateHasChanged();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            _snackbar.Add("Не удалось загрузить избранное.", Severity.Error);
        }
    }

    private async Task EditFavorite()
    {
        if (!_favoritesLoaded) await LoadFavorites();
        if (!_favoritesLoaded) return;

        BrowserPage browser;
        try { browser = await _js.InvokeAsync<BrowserPage>("cmdbFavoriteLocation"); }
        catch (JSDisconnectedException) { return; }
        var previous = _favorites;
        var location = new FavoriteNavigation(browser.Url, previous, _currentUser.MenuItems);
        var page = location.SavedPage;
        if (page is null)
        {
            var path = new Uri(browser.Url).AbsolutePath;
            var home = path.Equals("/types", StringComparison.OrdinalIgnoreCase);
            var icon = location.RegularItem?.Icon;
            if (home) icon = Icons.Material.Filled.Home;
            if (path.StartsWith("/types/itsystem/", StringComparison.OrdinalIgnoreCase))
                icon = Images.ForObjectType(Common.Models.ItSystem.ItSystem.OBJECT_TYPE);
            var title = home ? "Главная" : location.RegularItem?.Name ?? browser.Title;
            page = new(Guid.NewGuid(), location.Url, string.IsNullOrWhiteSpace(title) ? path : title, FavoriteIcons.NameOf(icon));
        }
        var parameters = new DialogParameters<DialogFavoritePage> { { d => d.Page, page } };
        var dialog = await _dialogService.ShowAsync<DialogFavoritePage>(
            location.SavedPage is null ? "Добавить в избранное" : "Редактировать избранное", parameters,
            Helper.DialogOptions with { FullWidth = true, MaxWidth = MaxWidth.Small });
        if (await dialog.Result is { Canceled: false, Data: FavoritePage edited })
        {
            FavoritePage[] next = location.SavedPage is null ? [.. previous, edited]
                : previous.Select(p => p.Id == edited.Id ? edited : p).ToArray();
            await SaveFavorites(previous, next);
        }
    }

    private async Task ManageFavorites()
    {
        var previous = _favorites;
        var parameters = new DialogParameters<DialogFavoritePages> { { d => d.Pages, previous } };
        var dialog = await _dialogService.ShowAsync<DialogFavoritePages>("Управление избранным", parameters,
            Helper.DialogOptions with { FullWidth = true, MaxWidth = MaxWidth.Small });
        if (await dialog.Result is { Canceled: false, Data: FavoritePage[] pages })
            await SaveFavorites(previous, pages);
    }

    private async Task SaveFavorites(FavoritePage[] previous, FavoritePage[] pages)
    {
        if (previous.SequenceEqual(pages)) return;
        var ct = _currentUser.Cts.Token;
        try
        {
            await _back.SaveFavoritePages(new(previous, pages), ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            _snackbar.Add("Избранное изменилось в другой вкладке. Проверьте обновлённый список и повторите изменение.", Severity.Warning);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            _snackbar.Add("Не удалось подтвердить сохранение избранного.", Severity.Error);
        }
        if (!ct.IsCancellationRequested) await LoadFavorites();
    }
}
