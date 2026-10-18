using System;
using System.Collections.Generic;
using System.Linq;
using Making.App.ViewModels;
using ReactiveUI;

namespace Making.App.Services;

/// <summary>
/// 页面导航服务，维护页面集合、当前页面以及前进/后退历史。
/// </summary>
public class PageNavigationService : ReactiveObject
{
    private readonly List<PageViewBase> _pages;
    private readonly Stack<PageViewBase> _navigationHistory = new();
    private readonly Stack<PageViewBase> _forwardHistory = new();

    private PageViewBase _activePage;

    /// <summary>
    /// 当前激活的页面。绑定到菜单的选中项时会自动记录导航历史。
    /// </summary>
    public PageViewBase ActivePage
    {
        get => _activePage;
        set
        {
            // TreeView 在筛选/刷新时可能把选中项置空，这里直接忽略。
            if (value is null || ReferenceEquals(_activePage, value))
            {
                return;
            }

            NavigateTo(value);
        }
    }

    public IReadOnlyList<PageViewBase> Pages => _pages.AsReadOnly();
    public bool CanGoBack => _navigationHistory.Count > 0;
    public bool CanGoForward => _forwardHistory.Count > 0;

    public PageNavigationService(List<PageViewBase> initialPages)
    {
        ArgumentNullException.ThrowIfNull(initialPages);

        if (initialPages.Count == 0)
        {
            throw new ArgumentException("Initial pages list cannot be empty.", nameof(initialPages));
        }

        _pages = new List<PageViewBase>(initialPages);
        _activePage = _pages[0];
        _activePage.IsActive = true;
    }

    public void AddPage(PageViewBase page)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (!_pages.Contains(page))
        {
            _pages.Add(page);
        }
    }

    public void RemovePage(PageViewBase page)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (!_pages.Contains(page))
        {
            return;
        }

        if (_pages.Count == 1)
        {
            throw new InvalidOperationException("不能移除导航服务中的最后一个页面。");
        }

        var wasActive = ReferenceEquals(_activePage, page);
        var index = _pages.IndexOf(page);

        _pages.Remove(page);
        RemoveFromHistory(_navigationHistory, page);
        RemoveFromHistory(_forwardHistory, page);

        if (wasActive)
        {
            var newIndex = Math.Min(index, _pages.Count - 1);
            _activePage.IsActive = false;
            _activePage = _pages[newIndex];
            _activePage.IsActive = true;
            RaiseNavigationStateChanged();
        }
    }

    public void NavigateTo(PageViewBase page)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (!_pages.Contains(page))
        {
            throw new ArgumentException("Page not found in navigation service.", nameof(page));
        }

        if (ReferenceEquals(_activePage, page))
        {
            return;
        }

        _navigationHistory.Push(_activePage);
        _forwardHistory.Clear();
        _activePage.IsActive = false;
        _activePage = page;
        _activePage.IsActive = true;
        RaiseNavigationStateChanged();
    }

    public void NavigateToIndex(int index)
    {
        if (index < 0 || index >= _pages.Count)
        {
            throw new IndexOutOfRangeException("Page index out of range.");
        }

        NavigateTo(_pages[index]);
    }

    public void GoBack()
    {
        if (!CanGoBack)
        {
            return;
        }

        _forwardHistory.Push(_activePage);
        _activePage.IsActive = false;
        _activePage = _navigationHistory.Pop();
        _activePage.IsActive = true;
        RaiseNavigationStateChanged();
    }

    public void GoForward()
    {
        if (!CanGoForward)
        {
            return;
        }

        _navigationHistory.Push(_activePage);
        _activePage.IsActive = false;
        _activePage = _forwardHistory.Pop();
        _activePage.IsActive = true;
        RaiseNavigationStateChanged();
    }

    public void RefreshActivePage()
    {
        RaiseNavigationStateChanged();
    }

    private void RaiseNavigationStateChanged()
    {
        this.RaisePropertyChanged(nameof(ActivePage));
        this.RaisePropertyChanged(nameof(CanGoBack));
        this.RaisePropertyChanged(nameof(CanGoForward));
    }

    private static void RemoveFromHistory(Stack<PageViewBase> history, PageViewBase page)
    {
        if (!history.Contains(page))
        {
            return;
        }

        var remaining = history.Where(item => !ReferenceEquals(item, page)).Reverse().ToList();
        history.Clear();

        foreach (var item in remaining)
        {
            history.Push(item);
        }
    }
}
