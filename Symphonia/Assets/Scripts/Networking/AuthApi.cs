using System;
using System.Collections;

/// <summary>Translates account requests and responses into outcomes for the menu.</summary>
internal sealed class AuthApi
{
    internal enum Result { Success, InvalidInput, InvalidCredentials, Duplicate, Unavailable, ProfileError }

    [Serializable] private class LoginRequest { public string username, password; }
    [Serializable] private class RegisterRequest { public string username, email, password; }
    [Serializable] private class Session { public string userId = "", username = "", accessToken = ""; }

    private readonly ApiClient client;

    internal AuthApi(ApiClient client) => this.client = client;

    internal IEnumerator Register(string username, string email, string password, Action<Result> complete)
    {
        var body = new RegisterRequest { username = username, email = email, password = password };
        return client.Post("/api/auth/register", body, response =>
            complete(response.Success ? Result.Success : Failure(response.Status)));
    }

    internal IEnumerator Login(string username, string password, Action<Result> complete)
    {
        var body = new LoginRequest { username = username, password = password };
        return client.Post("/api/auth/login", body, response =>
            complete(response.Success ? OpenProfile(response) : Failure(response.Status)));
    }

    private Result OpenProfile(ApiClient.Response response)
    {
        try
        {
            var session = response.ReadJson<Session>();
            if (session == null || !Guid.TryParseExact(session.userId, "D", out var id)
                || id == Guid.Empty || string.IsNullOrWhiteSpace(session.username)
                || string.IsNullOrWhiteSpace(session.accessToken))
                return Result.ProfileError;

            ProfileManager.SignIn(id, session.username, session.accessToken);
            ScoreSyncManager.Begin(client);
            return Result.Success;
        }
        catch (Exception)
        {
            // Malformed JSON or a local storage failure must leave the menu usable.
            return Result.ProfileError;
        }
    }

    private static Result Failure(long status) => status switch
    {
        400 => Result.InvalidInput,
        401 => Result.InvalidCredentials,
        409 => Result.Duplicate,
        _ => Result.Unavailable
    };
}
