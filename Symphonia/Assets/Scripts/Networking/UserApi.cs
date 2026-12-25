using System;
using System.Collections;
using System.Globalization;

/// <summary>Loads private account details for the current session only.</summary>
internal sealed class UserApi
{
    internal enum Result { Success, SignInRequired, Unavailable }

    [Serializable]
    internal sealed class Statistics
    {
        public long plays = 0, songs = 0, sRanks = 0;
        public double averageAccuracy = 0;
        public int highestCombo = 0;
    }

    [Serializable]
    internal sealed class Account
    {
        public string userId = "", username = "", email = "", createdAt = "";
        public Statistics statistics = null;
        internal DateTime CreatedAt { get; set; }
    }

    private readonly ApiClient client;
    internal UserApi(ApiClient client) => this.client = client;

    internal IEnumerator GetMe(Action<Result, Account> complete)
    {
        var token = ProfileManager.AccessToken;
        if (string.IsNullOrEmpty(token))
        {
            complete(Result.SignInRequired, null);
            yield break;
        }

        yield return client.GetAuthenticated("/api/users/me", token, response =>
        {
            // Never let a response from a previous login affect the current account.
            if (ProfileManager.AccessToken != token) return;
            if (response.Status == 401)
            {
                complete(Result.SignInRequired, null);
                return;
            }

            var account = response.Success ? ReadAccount(response) : null;
            complete(account == null ? Result.Unavailable : Result.Success, account);
        });
    }

    private static Account ReadAccount(ApiClient.Response response)
    {
        try
        {
            var account = response.ReadJson<Account>();
            if (account == null || account.userId != ProfileManager.Active.AccountId
                || string.IsNullOrWhiteSpace(account.username) || string.IsNullOrWhiteSpace(account.email)
                || !DateTime.TryParse(account.createdAt, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out var createdAt))
                return null;
            account.CreatedAt = createdAt;
            return account;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
