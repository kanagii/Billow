using Billow.Services;
using Xunit;

namespace Billow.Tests;

public class RecoveryLinkTests
{
    const string Base = "https://billow.example/reset-password";

    [Fact] public void ValidRecoveryFragment_IsRecovery() =>
        Assert.Equal(RecoveryLinkKind.Recovery, RecoveryLink.Classify(
            Base + "#access_token=aaa.bbb.ccc&expires_at=1&expires_in=3600&refresh_token=rrr&token_type=bearer&type=recovery"));

    [Fact] public void ExpiredOrUsedLink_IsExpired() =>
        Assert.Equal(RecoveryLinkKind.Expired, RecoveryLink.Classify(
            Base + "#error=access_denied&error_code=otp_expired&error_description=Email+link+is+invalid+or+has+expired"));

    [Fact] public void ErrorInQueryString_IsAlsoRead() =>
        Assert.Equal(RecoveryLinkKind.Expired, RecoveryLink.Classify(
            Base + "?error=access_denied&error_code=otp_expired&error_description=Email+link+is+invalid+or+has+expired"));

    [Fact] public void OtherError_IsInvalid() =>
        Assert.Equal(RecoveryLinkKind.Invalid, RecoveryLink.Classify(Base + "#error=server_error&error_description=Something+broke"));

    [Fact] public void SignupTokens_AreNotARecovery() =>
        Assert.Equal(RecoveryLinkKind.Invalid, RecoveryLink.Classify(
            Base + "#access_token=a&expires_in=3600&refresh_token=r&token_type=bearer&type=signup"));

    [Fact] public void RecoveryWithoutRefreshToken_IsInvalid() =>
        Assert.Equal(RecoveryLinkKind.Invalid, RecoveryLink.Classify(Base + "#access_token=a&type=recovery"));

    [Fact] public void PkceCode_IsInvalid() =>
        Assert.Equal(RecoveryLinkKind.Invalid, RecoveryLink.Classify(Base + "?code=abc"));

    [Fact] public void PlainVisitOrRefresh_IsNone()
    {
        Assert.Equal(RecoveryLinkKind.None, RecoveryLink.Classify(Base));
        Assert.Equal(RecoveryLinkKind.None, RecoveryLink.Classify(Base + "#"));
        Assert.Equal(RecoveryLinkKind.None, RecoveryLink.Classify("not a url"));
        Assert.False(RecoveryLink.HasAuthData(Base));
    }
}

public class PasswordRecoveryMessageTests
{
    [Fact] public void ForgotPassword_EmptyAndBadEmail_Rejected()
    {
        Assert.Equal("Enter your email address.", AuthMessages.ValidateEmail("  "));
        Assert.Equal("That doesn't look like a valid email address.", AuthMessages.ValidateEmail("kim@"));
        Assert.Equal("That doesn't look like a valid email address.", AuthMessages.ValidateEmail("kim example.com"));
        Assert.Null(AuthMessages.ValidateEmail(" kim@example.com "));
    }

    [Fact] public void NewPassword_SameMinimumAsSignUp()
    {
        Assert.Equal(AuthMessages.Validate("a@b.co", "12345", signUp: true), AuthMessages.ValidateNewPassword("12345", "12345"));
        Assert.Null(AuthMessages.Validate("a@b.co", "123456", signUp: true));
        Assert.Null(AuthMessages.ValidateNewPassword("123456", "123456"));
    }

    [Fact] public void NewPassword_EmptyAndMismatch_Rejected()
    {
        Assert.Equal("Enter a new password.", AuthMessages.ValidateNewPassword("", ""));
        Assert.Equal("The passwords don't match.", AuthMessages.ValidateNewPassword("abcdef", "abcdeg"));
    }

    [Fact] public void ResetRequest_Network_And_RateLimit_AreFriendly()
    {
        Assert.StartsWith("Can't reach the server", AuthMessages.FromRecoveryRequest(new HttpRequestException("TypeError: Failed to fetch")));
        Assert.StartsWith("Too many reset requests", AuthMessages.FromRecoveryRequest(new Exception("{\"code\":429,\"error_code\":\"over_email_send_rate_limit\",\"msg\":\"email rate limit exceeded\"}")));
        Assert.StartsWith("Too many reset requests", AuthMessages.FromRecoveryRequest(new Exception("For security purposes, you can only request this after 42 seconds.")));
    }

    [Fact] public void ResetRequest_NeverEchoesServerText()
    {
        var m = AuthMessages.FromRecoveryRequest(new Exception("User kim@example.com not found in auth.users"));
        Assert.DoesNotContain("kim@example.com", m);
        Assert.DoesNotContain("not found", m);
    }

    [Fact] public void PasswordUpdate_KnownFailures()
    {
        Assert.StartsWith("Choose a password you haven't used", AuthMessages.FromPasswordUpdate(new Exception("{\"error_code\":\"same_password\",\"msg\":\"New password should be different from the old password.\"}")));
        Assert.StartsWith("That password is too weak", AuthMessages.FromPasswordUpdate(new Exception("{\"error_code\":\"weak_password\"}")));
        Assert.StartsWith("Your reset link has expired", AuthMessages.FromPasswordUpdate(new Exception("Not Logged in.")));
        Assert.StartsWith("Your reset link has expired", AuthMessages.FromPasswordUpdate(new Exception("{\"code\":401,\"msg\":\"JWT expired\"}")));
        Assert.StartsWith("Can't reach the server", AuthMessages.FromPasswordUpdate(new Exception("Only supported when online")));
        Assert.Equal("We couldn't update your password. Please try again in a moment.", AuthMessages.FromPasswordUpdate(new Exception("boom")));
    }

    [Fact] public void RecoveryLink_SdkRejection_IsExpiredMessage() =>
        Assert.Equal(AuthMessages.ResetLinkExpired, AuthMessages.FromRecoveryLink(new Exception("{\"code\":403,\"msg\":\"token is expired\"}")));
}
