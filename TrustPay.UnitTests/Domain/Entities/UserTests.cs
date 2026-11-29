
using FluentAssertions.Equivalency;
using TrustPay.Domain.Entities;
using Xunit;
using FluentAssertions;
using TrustPay.Domain.Common;
using System.Text;
using NSubstitute;

namespace TrustPay.UnitTests.Domain.Entities
{
    public class UserTests
    {
        const int MaxRefreshTokens = 5;
        [Fact]
        public void AddRefreshTokeyn_ShouldAddTokenToUser_WhetDataIsValid()
        {
            var userResult = User.Create("ivan@trustpay.com", "Ivan ivanov", "HashedPassword123");
            var user = userResult.Value;
            var tokenValue = "sample_refresh_token_string";
            var expiresAt = DateTime.UtcNow.AddDays(7);

            user.AddRefreshToken(tokenValue, expiresAt);

            user.RefreshTokens.Should().HaveCount(1);

            var addedToken = user.RefreshTokens.Single();
            addedToken.TokenHash.Should().Be(tokenValue);
            addedToken.ExpireAt.Should().Be(expiresAt);
            addedToken.IsExpired.Should().BeFalse();


        }
        [Fact]
        public void RevokeRefreshToken_ShouldMarkTokenAsRevoked_WhenTokenExists()
        {
            var userResult = User.Create("ivan@trustpay.com", "Ivan ivanov", "HashedPassword123");
            var user = userResult.Value;
            var tokenValue = "token_to_revoke";
            user.AddRefreshToken(tokenValue, DateTime.UtcNow.AddDays(7));

            var result = user.RevokeRefreshToken(tokenValue);

            result.IsSuccess.Should().BeTrue();
            var token = user.RefreshTokens.Single(t => t.TokenHash == tokenValue);
            token.IsRevoked.Should().BeTrue();
        }
        
        [Fact]
        public void AddRefreshTokeyn_ShouldRemoveRevokedTokens_WhenTheyAreOverCounted()
        {
            var expectedCountOfTokens = 30;
            var currentCountOfTokens = 35;
            var validTokenHash = "valid-tokenHash-mok";
            var listOfTokensHashShouldBeDeleted = new List<string>();
            var listOfTokenHashShouldBe = new List<string>();
            var user = User.Create("ivan@trustpay.com", "Ivan ivanov", "HashedPassword123").Value;
            user.AddRefreshToken(validTokenHash, new DateTime(2028,10,10));
            for (int i = 0; i < currentCountOfTokens; i++)
            {
                if (i < currentCountOfTokens - expectedCountOfTokens)
                {
                    listOfTokensHashShouldBeDeleted.Add(validTokenHash+i);
                }
                if (i >=   currentCountOfTokens - expectedCountOfTokens)
                {
                    listOfTokenHashShouldBe.Add(validTokenHash+i);
                }
                user.AddRefreshToken(validTokenHash + i, new DateTime(2028, 10, 10));
                user.RevokeRefreshToken(validTokenHash+i);
                
            }
            user.RefreshTokens.Select(t => t.TokenHash).ToList().Should().Contain(validTokenHash);
            user.RefreshTokens.Count.Should().Be(expectedCountOfTokens + 1);
            foreach (var tokenHash in listOfTokensHashShouldBeDeleted)
            {
                user.RefreshTokens.Select(t => t.TokenHash).ToList().Should().NotContain(tokenHash);
            }
            foreach (var tokenHash in listOfTokenHashShouldBe)
            {
                user.RefreshTokens.Select(t=>t.TokenHash).ToList().Should().Contain(tokenHash);
            }
            

        }
        [Fact]
        public void AddRefreshToken_ShouldNotChangeVersion_WhenMethodFailed()
        {
            
            var user = User.Create("ivan@trustpay.com","Ivan ivanov",  "HashedPassword123").Value;
            var curVersion = user.Version;
            var validTokenHash = "valid-hash";

            var result =user.AddRefreshToken(validTokenHash, DateTime.UtcNow.AddDays(-7));
            var newVersion = user.Version;

            result.IsFailure.Should().BeTrue();
            curVersion.Should().Be(newVersion);
            user.RefreshTokens.Where(t => t.TokenHash == validTokenHash).SingleOrDefault().Should().BeNull();

        }
        [Fact]
        public void AddRefreshToken_ShouldChangeVersion_WhenMethodReturnSuccess()
        {
            var token = "valid token";
            var user = User.Create("ivan@trustpay.com", "Ivan ivanov", "HashedPassword123").Value;
            var versionBefore = user.Version;

            var result = user.AddRefreshToken(token,DateTime.UtcNow.AddDays(7));

            result.IsFailure.Should().BeFalse();
            user.RefreshTokens.Where(t => t.TokenHash == token).SingleOrDefault().Should().NotBeNull();
            versionBefore.Should().NotBe(user.Version);
        }
        [Fact]
        public void AddRefreshToken_CountOfTokensShouldBeValid_WhenAddingOverLimit()
        {
            var user = User.Create("ivan@trustpay.com", "Ivan ivanov", "HashedPassword123").Value;
            for (int i = 0; i < MaxRefreshTokens; i++)
            {
                user.AddRefreshToken($"Token-Hash{i}",DateTime.UtcNow.AddDays(i+5));
            }

            user.AddRefreshToken($"Token-HashTest",DateTime.UtcNow.AddDays(7));

            user.RefreshTokens.Where(t=>t.IsActive == true).Count().Should().Be(MaxRefreshTokens);
            user.RefreshTokens.Single(t => t.TokenHash == "Token-Hash0").IsRevoked.Should().BeTrue();
            user.RefreshTokens.Any(t => t.TokenHash == "Token-HashTest").Should().BeTrue();
        }
    }
}
