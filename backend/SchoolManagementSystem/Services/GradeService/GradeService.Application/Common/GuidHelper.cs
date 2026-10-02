using System.Security.Cryptography;
using System.Text;

namespace GradeService.Application.Common;

public static class GuidHelper
{
    public static Guid ToGuid(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Guid.NewGuid();
        }

        if (Guid.TryParse(input.Trim(), out var parsed))
        {
            return parsed;
        }

        using var md5 = MD5.Create();
        var hash = md5.ComputeHash(Encoding.UTF8.GetBytes(input.Trim().ToUpperInvariant()));
        return new Guid(hash);
    }
}