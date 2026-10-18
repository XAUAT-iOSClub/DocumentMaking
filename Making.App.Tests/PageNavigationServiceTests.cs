using Making.App.Services;
using Making.App.ViewModels;

namespace Making.App.Tests;

[TestFixture]
public class PageNavigationServiceTests
{
    [Test]
    public void Constructor_MarksFirstPageActive()
    {
        var first = new HomePageModel { Title = "First" };
        var second = new HomePageModel { Title = "Second" };

        var service = new PageNavigationService(new List<PageViewBase> { first, second });

        Assert.That(first.IsActive, Is.True);
        Assert.That(second.IsActive, Is.False);
        Assert.That(service.ActivePage, Is.SameAs(first));
    }

    [Test]
    public void NavigateTo_UpdatesActiveFlagsAndHistory()
    {
        var first = new HomePageModel { Title = "First" };
        var second = new HomePageModel { Title = "Second" };
        var service = new PageNavigationService(new List<PageViewBase> { first, second });

        service.NavigateTo(second);

        Assert.That(first.IsActive, Is.False);
        Assert.That(second.IsActive, Is.True);
        Assert.That(service.ActivePage, Is.SameAs(second));
        Assert.That(service.CanGoBack, Is.True);

        service.GoBack();

        Assert.That(first.IsActive, Is.True);
        Assert.That(second.IsActive, Is.False);
        Assert.That(service.ActivePage, Is.SameAs(first));
        Assert.That(service.CanGoForward, Is.True);
    }

    [Test]
    public void RemoveActivePage_ActivatesNeighbor()
    {
        var first = new HomePageModel { Title = "First" };
        var second = new HomePageModel { Title = "Second" };
        var service = new PageNavigationService(new List<PageViewBase> { first, second });

        service.RemovePage(first);

        Assert.That(first.IsActive, Is.False);
        Assert.That(second.IsActive, Is.True);
        Assert.That(service.ActivePage, Is.SameAs(second));
    }
}
