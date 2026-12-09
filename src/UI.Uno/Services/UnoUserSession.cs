using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;

namespace ClearMeasure.Bootcamp.UI.Uno.Services;

/// <summary>
/// Browser-persisted signed-in employee session backed by <c>localStorage</c>
/// (sharing <see cref="StorageKey"/> with Playwright storage-state sign-in).
/// </summary>
public sealed class UnoUserSession(IBus bus) : IUserSession
{
    /// <summary>Key written to <c>localStorage</c> for session persistence and Playwright storage state.</summary>
    public const string StorageKey = "bootcamp.userSession.username";

    private int _generation;
    private string? _cachedUserName;
    private bool _userNameResolved;
    private Employee? _cachedEmployee;
    private string? _employeeCachedForUserName;

    /// <inheritdoc />
    public event Action? AuthenticationStateChanged;

    /// <summary>Returns the currently cached username synchronously for outgoing HTTP headers.</summary>
    public string? CurrentUserNameSync => _userNameResolved ? _cachedUserName : BrowserInterop.GetStorage(StorageKey);

    /// <inheritdoc />
    public Task<string?> GetCurrentUserNameAsync()
    {
        if (!_userNameResolved)
        {
            _cachedUserName = BrowserInterop.GetStorage(StorageKey);
            if (string.IsNullOrWhiteSpace(_cachedUserName))
            {
                _cachedUserName = null;
            }

            _userNameResolved = true;
        }

        return Task.FromResult(_cachedUserName);
    }

    /// <inheritdoc />
    public async Task<Employee?> GetCurrentUserAsync()
    {
        var username = await GetCurrentUserNameAsync();
        if (string.IsNullOrEmpty(username))
        {
            return null;
        }

        if (_employeeCachedForUserName == username)
        {
            return _cachedEmployee;
        }

        var generation = _generation;
        var currentUser = await bus.Send(new EmployeeByUserNameQuery(username));
        if (currentUser == null)
        {
            throw new InvalidEmployeeLoginException();
        }

        if (generation == _generation)
        {
            _cachedEmployee = currentUser;
            _employeeCachedForUserName = username;
        }

        return currentUser;
    }

    /// <inheritdoc />
    public Task SignInAsync(string username)
    {
        BrowserInterop.SetStorage(StorageKey, username);
        ResetCache(username);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SignOutAsync()
    {
        BrowserInterop.RemoveStorage(StorageKey);
        ResetCache(null);
        return Task.CompletedTask;
    }

    private void ResetCache(string? newUserName)
    {
        _generation++;
        _cachedUserName = newUserName;
        _userNameResolved = true;
        _cachedEmployee = null;
        _employeeCachedForUserName = null;
        AuthenticationStateChanged?.Invoke();
    }
}
