namespace ERP.Application.Common;

public class PageQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    public int NormalizedPage => Math.Max(1, Page);

    public int NormalizedPageSize => Math.Clamp(PageSize, 1, 100);

    public int Skip
    {
        get
        {
            var skip = ((long)NormalizedPage - 1) * NormalizedPageSize;
            return (int)Math.Min(skip, int.MaxValue);
        }
    }
}
