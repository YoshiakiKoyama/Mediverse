using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>Sends JSON requests to one pinned HTTPS server.</summary>
internal sealed class ApiClient
{
    internal static readonly ApiClient Development = new ApiClient(
        "https://localhost:7084", "7DE872BB542ACB795D86B507152413C839C7283D79EED87F63B74F7732F8C33B");
    internal static readonly ApiClient Staging = new ApiClient(
        "https://192.168.0.245:7084", "591B9C75868DE4F99A30AECC7D2BEA425E1227BEEE31BB961E40D769F214D2B0");

    private readonly string baseUrl;
    private readonly string fingerprint;

    private ApiClient(string baseUrl, string fingerprint)
    {
        if (new Uri(baseUrl).Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("An HTTPS server is required.", nameof(baseUrl));

        this.baseUrl = baseUrl;
        this.fingerprint = fingerprint;
    }

    internal IEnumerator Post(string path, object body, Action<Response> complete, string token = null)
    {
        var request = UnityWebRequest.Post(baseUrl + path, JsonUtility.ToJson(body), "application/json");
        if (!string.IsNullOrEmpty(token)) request.SetRequestHeader("Authorization", "Bearer " + token);
        return Send(request, complete);
    }

    internal IEnumerator GetAuthenticated(string path, string token, Action<Response> complete)
    {
        if (string.IsNullOrWhiteSpace(token)) throw new ArgumentException("Missing access token.", nameof(token));
        var request = UnityWebRequest.Get(baseUrl + path);
        request.SetRequestHeader("Authorization", "Bearer " + token);
        return Send(request, complete);
    }

    private IEnumerator Send(UnityWebRequest request, Action<Response> complete)
    {
        using var ownedRequest = request;
        request.certificateHandler = new PinnedCertificate(fingerprint);
        request.timeout = 12;
        request.redirectLimit = 0;
        yield return request.SendWebRequest();
        complete(new Response(request));
    }

    internal readonly struct Response
    {
        internal readonly bool Success;
        internal readonly long Status;
        private readonly string json;

        internal Response(UnityWebRequest request)
        {
            Success = request.result == UnityWebRequest.Result.Success;
            Status = request.responseCode;
            json = Success ? request.downloadHandler.text : null;
        }

        internal T ReadJson<T>() => JsonUtility.FromJson<T>(json);
    }
}
