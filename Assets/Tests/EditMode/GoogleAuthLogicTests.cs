using System.Text;
using NUnit.Framework;
using TypeStrike.Core;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class GoogleAuthLogicTests
    {
        [Test]
        public void Base64UrlEncode_ProducesUrlSafeStringWithoutPadding()
        {
            byte[] input = new byte[] { 0xfb, 0xff, 0xbf, 0x3e };
            string encoded = GoogleAuthLogic.Base64UrlEncode(input);

            Assert.IsFalse(encoded.Contains("+"));
            Assert.IsFalse(encoded.Contains("/"));
            Assert.IsFalse(encoded.Contains("="));
            Assert.AreEqual("-_-_Pg", encoded);
        }

        [Test]
        public void ComputeCodeChallenge_MatchesRfc7636KnownVector()
        {
            // RFC 7636 Appendix B test vector
            string verifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
            string expectedChallenge = "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM";

            string challenge = GoogleAuthLogic.ComputeCodeChallenge(verifier);
            Assert.AreEqual(expectedChallenge, challenge);
        }

        [Test]
        public void BuildAuthorizationUrl_ContainsPkceAndLoopbackParameters()
        {
            string url = GoogleAuthLogic.BuildAuthorizationUrl(
                "my-client-id.apps.googleusercontent.com",
                "http://127.0.0.1:54321/",
                "state123",
                "challengeXYZ"
            );

            Assert.IsTrue(url.StartsWith(GoogleAuthLogic.AuthEndpoint));
            Assert.IsTrue(url.Contains("client_id=my-client-id.apps.googleusercontent.com"));
            Assert.IsTrue(url.Contains("redirect_uri=http%3A%2F%2F127.0.0.1%3A54321%2F"));
            Assert.IsTrue(url.Contains("response_type=code"));
            Assert.IsTrue(url.Contains("code_challenge=challengeXYZ"));
            Assert.IsTrue(url.Contains("code_challenge_method=S256"));
            Assert.IsTrue(url.Contains("state=state123"));
        }

        [Test]
        public void ParseCallbackQuery_ValidCodeAndMatchingState_ReturnsTrue()
        {
            bool ok = GoogleAuthLogic.ParseCallbackQuery(
                "?state=abc_123&code=4%2F0AfJohX&scope=email",
                "abc_123",
                out string code,
                out string error
            );

            Assert.IsTrue(ok);
            Assert.AreEqual("4/0AfJohX", code);
            Assert.IsNull(error);
        }

        [Test]
        public void ParseCallbackQuery_MismatchedState_ReturnsFalse()
        {
            bool ok = GoogleAuthLogic.ParseCallbackQuery(
                "?state=wrong_state&code=4%2F0AfJohX",
                "expected_state",
                out string code,
                out string error
            );

            Assert.IsFalse(ok);
            Assert.IsNotNull(error);
            StringAssert.Contains("mismatch", error);
        }

        [Test]
        public void ParseCallbackQuery_ErrorParameter_ReturnsFalseWithError()
        {
            bool ok = GoogleAuthLogic.ParseCallbackQuery(
                "?error=access_denied&state=abc",
                "abc",
                out string code,
                out string error
            );

            Assert.IsFalse(ok);
            StringAssert.Contains("access_denied", error);
        }

        [Test]
        public void TryParseCredentialsJson_SupportsInstalledAndFlatFormats()
        {
            string googleDownloadJson = "{\"installed\":{\"client_id\":\"cid123\",\"client_secret\":\"sec456\"}}";
            Assert.IsTrue(GoogleAuthLogic.TryParseCredentialsJson(googleDownloadJson, out string id1, out string sec1));
            Assert.AreEqual("cid123", id1);
            Assert.AreEqual("sec456", sec1);

            string flatJson = "{\"client_id\":\"cidFlat\",\"client_secret\":\"secFlat\"}";
            Assert.IsTrue(GoogleAuthLogic.TryParseCredentialsJson(flatJson, out string id2, out string sec2));
            Assert.AreEqual("cidFlat", id2);
            Assert.AreEqual("secFlat", sec2);
        }
    }
}
