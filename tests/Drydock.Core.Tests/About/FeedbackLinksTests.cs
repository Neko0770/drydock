using Drydock.Core.About;
using Drydock.Core.Apps;

namespace Drydock.Core.Tests.About;

public class FeedbackLinksTests
{
    [Fact]
    public void A_bug_report_opens_the_issue_form_with_the_versions()
    {
        var url = FeedbackLinks.NewIssue(FeedbackKind.Bug, "0.1.0", "Windows 11 (10.0.26100)");

        Assert.Equal("https://github.com/Neko0770/drydock/issues/new?template=error.yml&version=0.1.0&windows=Windows%2011%20%2810.0.26100%29", url);
        Assert.True(LinkPolicy.IsSafe(url));
    }
}
