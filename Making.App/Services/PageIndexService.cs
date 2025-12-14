using System.Collections.Generic;
using System.Linq;
using Making.App.ViewModels;
using ReactiveUI;

namespace Making.App.Services;

public class PageIndexService : ReactiveObject
{
    private readonly List<PageViewBase> _indexedPages;

    public IReadOnlyList<PageViewBase> IndexedPages => _indexedPages.AsReadOnly();

    public string SearchQuery
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    public string SelectedCategory
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    public List<string> SelectedTags
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = new();

    public bool IsSearching
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public IReadOnlyList<string> AvailableCategories => GetAvailableCategories();
    public IReadOnlyList<string> AvailableTags => GetAvailableTags();

    public PageIndexService()
    {
        _indexedPages = new List<PageViewBase>();
    }

    public void AddPage(PageViewBase page)
    {
        if (!_indexedPages.Contains(page))
        {
            _indexedPages.Add(page);
            this.RaisePropertyChanged(nameof(AvailableCategories));
            this.RaisePropertyChanged(nameof(AvailableTags));
        }
    }

    public void RemovePage(PageViewBase page)
    {
        if (_indexedPages.Remove(page))
        {
            this.RaisePropertyChanged(nameof(AvailableCategories));
            this.RaisePropertyChanged(nameof(AvailableTags));
        }
    }

    public void UpdatePage(PageViewBase page)
    {
        if (_indexedPages.Contains(page))
        {
            this.RaisePropertyChanged(nameof(AvailableCategories));
            this.RaisePropertyChanged(nameof(AvailableTags));
        }
    }

    public void ClearIndex()
    {
        _indexedPages.Clear();
        this.RaisePropertyChanged(nameof(AvailableCategories));
        this.RaisePropertyChanged(nameof(AvailableTags));
    }

    public List<PageViewBase> SearchPages(string query, bool includeCategories = true, bool includeTags = true,
        bool includeDescription = true)
    {
        IsSearching = !string.IsNullOrWhiteSpace(query);

        if (string.IsNullOrWhiteSpace(query))
        {
            return new List<PageViewBase>(_indexedPages);
        }

        var lowerQuery = query.ToLower();

        return _indexedPages.Where(page =>
            page.Title.ToLower().Contains(lowerQuery) ||
            (includeDescription && page.Description.ToLower().Contains(lowerQuery)) ||
            (includeCategories && page.Category.ToLower().Contains(lowerQuery)) ||
            (includeTags && page.Tags.Any(tag => tag.ToLower().Contains(lowerQuery)))
        ).ToList();
    }

    public List<PageViewBase> FilterPages(string category = "", List<string>? tags = null)
    {
        var filtered = new List<PageViewBase>(_indexedPages);

        if (!string.IsNullOrWhiteSpace(category))
        {
            filtered = filtered.Where(page => page.Category.Equals(category)).ToList();
        }

        if (tags != null && tags.Count > 0)
        {
            filtered = filtered.Where(page => tags.All(tag => page.Tags.Contains(tag))).ToList();
        }

        return filtered;
    }

    public List<PageViewBase> GetPagesByCategory(string category)
    {
        return _indexedPages.Where(page => page.Category.Equals(category)).ToList();
    }

    public List<PageViewBase> GetPagesByTag(string tag)
    {
        return _indexedPages.Where(page => page.Tags.Contains(tag)).ToList();
    }

    public List<PageViewBase> GetRecentPages(int count = 5)
    {
        // 这里可以根据需要实现最近访问的页面逻辑
        // 暂时返回前N个页面
        return _indexedPages.Take(count).ToList();
    }

    public List<PageViewBase> SortPages(IEnumerable<PageViewBase> pages, string sortBy = "Title", bool ascending = true)
    {
        var sorted = new List<PageViewBase>(pages);

        switch (sortBy.ToLower())
        {
            case "title":
                sorted = ascending
                    ? sorted.OrderBy(p => p.Title).ToList()
                    : sorted.OrderByDescending(p => p.Title).ToList();
                break;
            case "category":
                sorted = ascending
                    ? sorted.OrderBy(p => p.Category).ToList()
                    : sorted.OrderByDescending(p => p.Category).ToList();
                break;
            case "tags":
                sorted = ascending
                    ? sorted.OrderBy(p => p.Tags.Count).ToList()
                    : sorted.OrderByDescending(p => p.Tags.Count).ToList();
                break;
        }

        return sorted;
    }

    private List<string> GetAvailableCategories()
    {
        return _indexedPages
            .Where(page => !string.IsNullOrWhiteSpace(page.Category))
            .Select(page => page.Category)
            .Distinct()
            .OrderBy(category => category)
            .ToList();
    }

    private List<string> GetAvailableTags()
    {
        return _indexedPages
            .SelectMany(page => page.Tags)
            .Distinct()
            .OrderBy(tag => tag)
            .ToList();
    }

    public void ResetFilters()
    {
        SearchQuery = string.Empty;
        SelectedCategory = string.Empty;
        SelectedTags.Clear();
        IsSearching = false;
    }

    public List<PageViewBase> ExecuteSearch()
    {
        IsSearching = true;

        var results = SearchPages(SearchQuery);

        if (!string.IsNullOrWhiteSpace(SelectedCategory))
        {
            results = results.Where(page => page.Category.Equals(SelectedCategory)).ToList();
        }

        if (SelectedTags.Count > 0)
        {
            results = results.Where(page => SelectedTags.All(tag => page.Tags.Contains(tag))).ToList();
        }

        return results;
    }
}