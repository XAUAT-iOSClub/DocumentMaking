using System.Collections.Generic;
using Making.App.ViewModels;
using ReactiveUI;

namespace Making.App.Services;

public class PageNavigationService : ReactiveObject
{
    private readonly List<PageViewBase> _pages = new();
    private readonly Stack<PageViewBase> _navigationHistory = new();
    private readonly Stack<PageViewBase> _forwardHistory = new();
    
    private PageViewBase _activePage;
    
    public PageViewBase ActivePage
    {
        get => _activePage;
        private set => this.RaiseAndSetIfChanged(ref _activePage, value);
    }
    
    public IReadOnlyList<PageViewBase> Pages => _pages.AsReadOnly();
    public bool CanGoBack => _navigationHistory.Count > 0;
    public bool CanGoForward => _forwardHistory.Count > 0;
    
    public PageNavigationService(List<PageViewBase> initialPages)
    {
        if (initialPages.Count == 0)
        {
            throw new System.ArgumentException("Initial pages list cannot be empty.", nameof(initialPages));
        }
        
        _pages.AddRange(initialPages);
        _activePage = initialPages[0];
    }
    
    public void AddPage(PageViewBase page)
    {
        if (!_pages.Contains(page))
        {
            _pages.Add(page);
        }
    }
    
    public void RemovePage(PageViewBase page)
    {
        if (_pages.Contains(page))
        {
            if (_activePage == page && _pages.Count > 1)
            {
                var index = _pages.IndexOf(page);
                var newIndex = index == 0 ? 1 : index - 1;
                NavigateTo(_pages[newIndex]);
            }
            
            _pages.Remove(page);
        }
    }
    
    public void NavigateTo(PageViewBase page)
    {
        if (!_pages.Contains(page))
        {
            throw new System.ArgumentException("Page not found in navigation service.", nameof(page));
        }
        
        if (_activePage != page)
        {
            _navigationHistory.Push(_activePage);
            _forwardHistory.Clear();
            _activePage = page;
        }
    }
    
    public void NavigateToIndex(int index)
    {
        if (index < 0 || index >= _pages.Count)
        {
            throw new System.IndexOutOfRangeException("Page index out of range.");
        }
        
        NavigateTo(_pages[index]);
    }
    
    public void GoBack()
    {
        if (CanGoBack)
        {
            _forwardHistory.Push(_activePage);
            _activePage = _navigationHistory.Pop();
        }
    }
    
    public void GoForward()
    {
        if (CanGoForward)
        {
            _navigationHistory.Push(_activePage);
            _activePage = _forwardHistory.Pop();
        }
    }
    
    public void RefreshActivePage()
    {
        this.RaisePropertyChanged(nameof(ActivePage));
    }
}