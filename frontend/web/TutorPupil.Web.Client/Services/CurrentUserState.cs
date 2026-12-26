using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;

namespace TutorPupil.Web.Client.Services;

/// <summary>Кэширует текущего пользователя и профиль на время жизни Blazor-сессии.</summary>
public sealed class CurrentUserState
{
    private readonly AuthService _auth;
    private CurrentUserDto? _user;
    private bool _loaded;
    private Task<CurrentUserDto?>? _pending;
    private int _version;

    public CurrentUserState(AuthService auth) => _auth = auth;

    public CurrentUserDto? User => _user;

    public async Task<CurrentUserDto?> GetAsync(bool force = false)
    {
        if (_loaded && !force)
        {
            return _user;
        }

        if (!force && _pending is not null)
        {
            return await _pending;
        }

        _pending = LoadAsync();
        try
        {
            return await _pending;
        }
        finally
        {
            _pending = null;
        }
    }

    /// <summary>Сбросить кэш после входа или выхода.</summary>
    public void Reset()
    {
        _version++;
        _user = null;
        _loaded = false;
        _pending = null;
    }

    private async Task<CurrentUserDto?> LoadAsync()
    {
        var version = _version;
        if (!_auth.HasToken)
        {
            if (version == _version)
            {
                _user = null;
                _loaded = true;
            }
            return null;
        }

        var result = await _auth.GetMeAsync();
        if (version != _version)
        {
            return _user;
        }

        _user = result.IsSuccess ? result.Value : null;
        _loaded = true;
        return _user;
    }

    public async Task<bool> IsInRoleAsync(string role, bool force = false)
    {
        var user = await GetAsync(force);
        return user is not null && string.Equals(user.Role, role, StringComparison.OrdinalIgnoreCase);
    }
}
