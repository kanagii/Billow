using Billow.Services;
using Xunit;

namespace Billow.Tests;

public class AuthMessagesTests
{
    static string Msg(string raw, bool signUp = false) => AuthMessages.From(new Exception(raw), signUp);

    [Fact] public void WrongPassword_Json_IsFriendly() =>
        Assert.Equal(AuthMessages.BadCredentials, Msg("{\"code\":400,\"error_code\":\"invalid_credentials\",\"msg\":\"Invalid login credentials\"}"));

    [Fact] public void UnknownEmail_SameAnswer_AsWrongPassword() =>
        Assert.Equal(Msg("Invalid login credentials"), Msg("{\"error\":\"invalid_grant\",\"error_description\":\"Invalid login credentials\"}"));

    [Fact] public void BadRequest_StatusOnly_IsBadCredentials() =>
        Assert.Equal(AuthMessages.BadCredentials, Msg("Response status code does not indicate success: 400 (Bad Request)."));

    [Fact] public void InvalidApiKey_IsNotReportedAsBadPassword()
    {
        var m = Msg("{\"message\":\"Invalid API key\",\"hint\":\"Double check your Supabase `anon` or `service_role` API key.\"}");
        Assert.Equal(false, m == AuthMessages.BadCredentials);
        Assert.Equal(true, m.Contains("Supabase key"));
    }

    [Fact] public void FetchFailure_IsConnectionMessage()
    {
        Assert.Equal(true, AuthMessages.From(new HttpRequestException("TypeError: Failed to fetch")).StartsWith("Can't reach the server"));
        Assert.Equal(true, Msg("Load failed").StartsWith("Can't reach the server"));
        Assert.Equal(true, AuthMessages.From(new Exception("outer", new HttpRequestException("Name or service not known"))).StartsWith("Can't reach the server"));
    }

    [Fact] public void EmailNotConfirmed() =>
        Assert.Equal(true, Msg("{\"code\":400,\"error_code\":\"email_not_confirmed\",\"msg\":\"Email not confirmed\"}").StartsWith("Please confirm your email"));

    [Fact] public void RateLimited() =>
        Assert.Equal(true, Msg("{\"code\":429,\"error_code\":\"over_request_rate_limit\",\"msg\":\"Request rate limit reached\"}").StartsWith("Too many attempts"));

    [Fact] public void SignUp_AlreadyRegistered() =>
        Assert.Equal(true, Msg("User already registered", signUp: true).StartsWith("An account with this email already exists"));

    [Fact] public void SignUp_WeakPassword() =>
        Assert.Equal(true, Msg("Password should be at least 6 characters.", signUp: true).StartsWith("That password is too weak"));

    [Fact] public void SignUp_NeverSaysIncorrectPassword() =>
        Assert.Equal(false, Msg("400 Bad Request", signUp: true) == AuthMessages.BadCredentials);

    [Fact] public void Unknown_IsGeneric_AndNeverLeaksRawText()
    {
        var raw = "NpgsqlException: relation \"auth.users\" kaboom {\"x\":1}";
        var m = Msg(raw);
        Assert.Equal("We couldn't sign you in. Please try again in a moment.", m);
        Assert.Equal(false, m.Contains("kaboom") || m.Contains("{"));
    }

    [Fact] public void Validate_EmptyAndMalformed()
    {
        Assert.Equal("Enter your email and password.", AuthMessages.Validate("", ""));
        Assert.Equal("Enter your email address.", AuthMessages.Validate("  ", "pw"));
        Assert.Equal("That doesn't look like a valid email address.", AuthMessages.Validate("nobody", "pw"));
        Assert.Equal("That doesn't look like a valid email address.", AuthMessages.Validate("a@b", "pw"));
        Assert.Equal("That doesn't look like a valid email address.", AuthMessages.Validate("a b@c.com", "pw"));
        Assert.Equal("Enter your password.", AuthMessages.Validate("a@b.com", ""));
        Assert.Null(AuthMessages.Validate("kim@example.com", "x"));
    }

    [Fact] public void Validate_SignUpNeedsSixChars()
    {
        Assert.Equal("Use a password with at least 6 characters.", AuthMessages.Validate("a@b.com", "12345", signUp: true));
        Assert.Null(AuthMessages.Validate("a@b.com", "123456", signUp: true));
    }
}
