namespace OdevPortali.Models;

/// <summary>Sayfalama bilgisi; _Sayfalama partial'ı listenin tipini bilmeden bunu kullanır.</summary>
public interface IPageInfo
{
    int Page { get; }
    int PageSize { get; }
    int TotalCount { get; }
    int TotalPages { get; }
    bool HasPrevious { get; }
    bool HasNext { get; }
}

/// <summary>
/// Bir sayfalık kayıt + sayfalama bilgisi. List&lt;T&gt;'den türediği için view'larda normal liste gibi dönülebilir.
/// </summary>
public class PagedList<T> : List<T>, IPageInfo
{
    public int Page { get; }
    public int PageSize { get; }
    public int TotalCount { get; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    public PagedList(IEnumerable<T> items, int page, int pageSize, int totalCount) : base(items)
    {
        Page = page;
        PageSize = pageSize;
        TotalCount = totalCount;
    }
}
