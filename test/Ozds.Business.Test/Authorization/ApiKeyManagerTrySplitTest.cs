using Microsoft.Extensions.Options;
using Ozds.Business.Authorization;
using Ozds.Business.Options;

namespace Ozds.Business.Test.Authorization;

public class ApiKeyManagerTrySplitTest
{
  public static IEnumerable<string> MalformedTokens()
  {
    return new List<string> { "", "garbage", ":", ":value", "id:" };
  }

  [Test]
  [MethodDataSource(nameof(MalformedTokens))]
  public void TrySplitRejectsMalformedToken(string token)
  {
    var manager = CreateManager();

    var result = manager.TrySplit(token, out var id, out var value);

    result.Should().BeFalse();
    id.Should().BeEmpty();
    value.Should().BeEmpty();
  }

  [Test]
  public void TrySplitAcceptsWellFormedToken()
  {
    var manager = CreateManager();

    var result = manager.TrySplit(
      "the-id:the-value",
      out var id,
      out var value
    );

    result.Should().BeTrue();
    id.Should().Be("the-id");
    value.Should().Be("the-value");
  }

  [Test]
  public void TrySplitKeepsSeparatorsWithinValue()
  {
    var manager = CreateManager();

    var result = manager.TrySplit("the-id:a:b:c", out var id, out var value);

    result.Should().BeTrue();
    id.Should().Be("the-id");
    value.Should().Be("a:b:c");
  }

  private static ApiKeyManager CreateManager()
  {
    return new ApiKeyManager(
      new OptionsWrapper<OzdsBusinessOptions>(
        new OzdsBusinessOptions
        {
          Authorization = new OzdsBusinessAuthorizationOptions
          {
            HmacSecret = "dGVzdC1zZWNyZXQtZm9yLXVuaXQtdGVzdHMtb25seQ",
          },
        }
      )
    );
  }
}
