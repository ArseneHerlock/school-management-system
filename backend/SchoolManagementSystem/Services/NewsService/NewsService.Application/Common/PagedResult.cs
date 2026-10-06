namespace NewsService.Application.DTOs;

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Trang,
    int SoLuongMoiTrang,
    int TongSoTrang)
{
    public static PagedResult<T> Tao(
        IReadOnlyList<T> items,
        int total,
        int trang,
        int soLuongMoiTrang)
    {
        if (trang < 1)
            throw new ArgumentOutOfRangeException(nameof(trang));
        if (soLuongMoiTrang < 1)
            throw new ArgumentOutOfRangeException(nameof(soLuongMoiTrang));

        var tongSoTrang = (int)Math.Ceiling(total / (double)soLuongMoiTrang);
        return new PagedResult<T>(items, total, trang, soLuongMoiTrang, tongSoTrang);
    }
}
