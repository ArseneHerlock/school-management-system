using NewsService.Domain.Common;

namespace NewsService.Domain.Entities;

/// <summary>Nội dung chi tiết (body) của tin tức — quan hệ 1-1 với TinTuc</summary>
public class ChiTietTinTuc : Entity
{
    public Guid TinTucId { get; private set; }

    /// <summary>Nội dung HTML/Markdown của bài tin</summary>
    public string NoiDung { get; private set; } = string.Empty;

    private ChiTietTinTuc() { }

    public static ChiTietTinTuc Tao(Guid tinTucId, string noiDung)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(noiDung);
        return new ChiTietTinTuc
        {
            TinTucId = tinTucId,
            NoiDung = noiDung
        };
    }

    public void CapNhatNoiDung(string noiDung)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(noiDung);
        NoiDung = noiDung;
    }
}
