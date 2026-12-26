using Tacita.Core;
using Xunit;

namespace Tacita.Core.Tests;

public sealed class RemoteApiTests
{
    private const string Token = "0123456789abcdef0123456789abcdef";

    private static string Request(string method, string path, string? token = Token, string extra = "") =>
        $"{method} {path} HTTP/1.1\r\nHost: tacita\r\n" +
        (token is null ? "" : $"Authorization: Bearer {token}\r\n") +
        extra + "\r\n";

    [Fact]
    public void State_needs_get_and_a_valid_token()
    {
        var api = new RemoteApi(Token, allowUnmute: false);

        var ok = api.Handle(Request("GET", "/state"), MicState.Muted);
        Assert.Equal(200, ok.StatusCode);
        Assert.Equal("{\"muted\":true}", ok.Body);

        Assert.Equal(401, api.Handle(Request("GET", "/state", token: null), MicState.Muted).StatusCode);
        Assert.Equal(401, api.Handle(Request("GET", "/state", token: "wrong"), MicState.Muted).StatusCode);
        Assert.Equal(405, api.Handle(Request("POST", "/state"), MicState.Muted).StatusCode);
    }

    [Fact]
    public void Custom_header_works_like_bearer()
    {
        var api = new RemoteApi(Token, allowUnmute: false);
        var request = $"GET /state HTTP/1.1\r\nX-Tacita-Token: {Token}\r\n\r\n";
        Assert.Equal(200, api.Handle(request, MicState.Unmuted).StatusCode);
    }

    [Fact]
    public void Commands_need_post_and_report_the_resulting_state()
    {
        var api = new RemoteApi(Token, allowUnmute: true);

        var mute = api.Handle(Request("POST", "/mute"), MicState.Unmuted);
        Assert.Equal(RemoteAction.Mute, mute.Action);
        Assert.Equal("{\"muted\":true}", mute.Body);

        var unmute = api.Handle(Request("POST", "/unmute"), MicState.Muted);
        Assert.Equal(RemoteAction.Unmute, unmute.Action);
        Assert.Equal("{\"muted\":false}", unmute.Body);

        Assert.Equal("{\"muted\":true}", api.Handle(Request("POST", "/toggle"), MicState.Unmuted).Body);
        Assert.Equal(405, api.Handle(Request("GET", "/mute"), MicState.Unmuted).StatusCode);
    }

    [Fact]
    public void Unmute_is_refused_unless_allowed()
    {
        var api = new RemoteApi(Token, allowUnmute: false);

        Assert.Equal(403, api.Handle(Request("POST", "/unmute"), MicState.Muted).StatusCode);
        // A toggle on a muted or unknown microphone would open it.
        Assert.Equal(403, api.Handle(Request("POST", "/toggle"), MicState.Muted).StatusCode);
        Assert.Equal(403, api.Handle(Request("POST", "/toggle"), MicState.Unknown).StatusCode);

        Assert.Equal(200, api.Handle(Request("POST", "/toggle"), MicState.Unmuted).StatusCode);
        Assert.Equal(200, api.Handle(Request("POST", "/mute"), MicState.Muted).StatusCode);
    }

    [Theory]
    [InlineData(MicState.Unmuted, RemoteAction.Mute)]
    [InlineData(MicState.Muted, RemoteAction.Unmute)]
    public void A_toggle_is_settled_with_the_state_it_was_checked_against(MicState state, RemoteAction expected)
    {
        var response = new RemoteApi(Token, allowUnmute: true).Handle(Request("POST", "/toggle"), state);
        Assert.Equal(expected, response.Action);
    }

    [Fact]
    public void Requests_with_an_Origin_header_are_refused_even_with_the_token()
    {
        var api = new RemoteApi(Token, allowUnmute: true);
        var response = api.Handle(Request("POST", "/mute", extra: "Origin: https://evil.example\r\n"), MicState.Unmuted);
        Assert.Equal(403, response.StatusCode);
        Assert.Null(response.Action);
    }

    [Fact]
    public void Unknown_paths_and_garbage_are_rejected()
    {
        var api = new RemoteApi(Token, allowUnmute: true);
        Assert.Equal(404, api.Handle(Request("GET", "/nope"), MicState.Muted).StatusCode);
        Assert.Equal(400, api.Handle("nonsense\r\n\r\n", MicState.Muted).StatusCode);
        Assert.Equal(400, api.Handle("GET /state HTTP/1.1\r\nbroken header\r\n\r\n", MicState.Muted).StatusCode);
        // Without a token even unknown paths answer 401, so nothing can be probed.
        Assert.Equal(401, api.Handle(Request("GET", "/nope", token: null), MicState.Muted).StatusCode);
    }

    [Fact]
    public void Five_failures_lock_out_for_a_minute_even_for_the_right_token()
    {
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var api = new RemoteApi(Token, allowUnmute: true, () => now);

        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(401, api.Handle(Request("GET", "/state", token: "guess" + i), MicState.Muted).StatusCode);
        }

        Assert.Equal(429, api.Handle(Request("GET", "/state"), MicState.Muted).StatusCode);

        now = now.AddSeconds(61);
        Assert.Equal(200, api.Handle(Request("GET", "/state"), MicState.Muted).StatusCode);
    }

    [Fact]
    public void Requests_without_a_token_do_not_lock_out_the_real_client()
    {
        // Any web page can send these with <img src="http://127.0.0.1:8765/state">.
        var api = new RemoteApi(Token, allowUnmute: true);
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(401, api.Handle(Request("GET", "/state", token: null), MicState.Muted).StatusCode);
        }

        Assert.Equal(200, api.Handle(Request("POST", "/mute"), MicState.Unmuted).StatusCode);
    }

    [Fact]
    public void Response_has_a_correct_content_length()
    {
        var http = new RemoteApi(Token, allowUnmute: true)
            .Handle(Request("GET", "/state"), MicState.Unmuted).ToHttp();
        Assert.StartsWith("HTTP/1.1 200 OK\r\n", http);
        Assert.Contains("Content-Length: 15\r\n", http);
        Assert.EndsWith("\r\n\r\n{\"muted\":false}", http);
    }

    [Theory]
    [InlineData("toggle", RemoteAction.Toggle)]
    [InlineData("--MUTE", RemoteAction.Mute)]
    [InlineData("--unmute", RemoteAction.Unmute)]
    [InlineData("/status", RemoteAction.Status)]
    public void Parses_actions(string text, RemoteAction expected)
    {
        var parsed = RemoteApi.TryParseAction(text, out var action);
        Assert.True(parsed);
        Assert.Equal(expected, action);
    }

    [Theory]
    [InlineData("")]
    [InlineData("--restart")]
    [InlineData("pause")]
    public void Rejects_unknown_actions(string text) =>
        Assert.False(RemoteApi.TryParseAction(text, out _));

    [Fact]
    public void Tokens_are_long_and_unique()
    {
        var a = RemoteApi.NewToken();
        Assert.Equal(32, a.Length);
        Assert.NotEqual(a, RemoteApi.NewToken());
    }
}
