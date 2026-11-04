using System;
using System.Collections.Generic;
using System.Linq;

namespace HealthService.Application.Common.WhoStandards
{
    /// <summary>
    /// Điểm chuẩn theo phân vị Z-score của WHO (-3SD, -2SD, -1SD, Median, +1SD, +2SD, +3SD)
    /// </summary>
    public sealed record WhoPoint(
        decimal SdNeg3,
        decimal SdNeg2,
        decimal SdNeg1,
        decimal Median,
        decimal SdPos1,
        decimal SdPos2,
        decimal SdPos3
    );

    /// <summary>
    /// Kết quả đánh giá phát triển thể chất của trẻ theo chuẩn WHO (0 - 5 tuổi / 0 - 60 tháng)
    /// </summary>
    public sealed class WhoEvaluationResult
    {
        public int ThangTuoi { get; set; }
        public string GioiTinh { get; set; } = "Nam"; // "Nam" hoặc "Nữ"
        public decimal CanNang { get; set; } // kg
        public decimal ChieuCao { get; set; } // cm

        // Chỉ số Z-Score
        public decimal Haz { get; set; } // Height-for-Age Z-score
        public decimal Waz { get; set; } // Weight-for-Age Z-score
        public decimal Whz { get; set; } // Weight-for-Height Z-score

        // Mã phân loại
        public string CodeHaz { get; set; } = string.Empty;
        public string CodeWaz { get; set; } = string.Empty;
        public string CodeWhz { get; set; } = string.Empty;

        // Kết luận y khoa chính thức theo chuẩn WHO / Viện Dinh Dưỡng
        public string KetLuanHaz { get; set; } = string.Empty;
        public string KetLuanWaz { get; set; } = string.Empty;
        public string KetLuanWhz { get; set; } = string.Empty;

        // Đánh giá tổng quan & Can thiệp
        public string KetLuanTongThe { get; set; } = string.Empty;
        public string TrangThaiTheTrang { get; set; } = "BINH_THUONG"; // BINH_THUONG | THAP_COI | NHE_CAN | GAY_COM | NGUY_CO_THUA_CAN | THUA_CAN | BEO_PHI
        public bool CanCanThiep { get; set; }
        public string LoiKhuyen { get; set; } = string.Empty;
    }

    /// <summary>
    /// Tọa độ điểm chuẩn WHO để vẽ biểu đồ đường cong tăng trưởng (Growth Chart)
    /// </summary>
    public sealed class WhoChartCurvePoint
    {
        public decimal X { get; set; } // Tháng tuổi hoặc Chiều cao (cm)
        public decimal SdNeg3 { get; set; }
        public decimal SdNeg2 { get; set; }
        public decimal SdNeg1 { get; set; }
        public decimal Median { get; set; }
        public decimal SdPos1 { get; set; }
        public decimal SdPos2 { get; set; }
        public decimal SdPos3 { get; set; }
    }

    /// <summary>
    /// Bộ động cơ tính toán và chuẩn hóa tăng trưởng trẻ em theo WHO Child Growth Standards (0-60 tháng)
    /// Tham chiếu chuẩn chính thức từ WHO 2006 và Viện Dinh Dưỡng Quốc Gia (Bộ Y tế Việt Nam)
    /// </summary>
    public static class WhoGrowthStandardsService
    {
        /// <summary>
        /// Tính số tháng tuổi từ Ngày sinh đến Ngày đo
        /// </summary>
        public static int CalculateAgeInMonths(DateTime ngaySinh, DateTime ngayDo)
        {
            if (ngayDo < ngaySinh) return 0;
            var months = ((ngayDo.Year - ngaySinh.Year) * 12) + (ngayDo.Month - ngaySinh.Month);
            if (ngayDo.Day < ngaySinh.Day) months--;
            return Math.Clamp(months, 0, 60);
        }

        /// <summary>
        /// Chuẩn hóa giới tính: "Nam", "Trai", "M", "Boy" -> true (Nam), ngược lại -> false (Nữ)
        /// </summary>
        public static bool IsMale(string? gender)
        {
            if (string.IsNullOrWhiteSpace(gender)) return true;
            var g = gender.Trim().ToUpperInvariant();
            return g.StartsWith("N") && g != "NỮ" && g != "NU"
                || g == "M"
                || g == "BOY"
                || g == "TRAI"
                || g == "NAM";
        }

        /// <summary>
        /// Đánh giá toàn diện thể trạng trẻ (HAZ, WAZ, WHZ) theo chuẩn WHO
        /// </summary>
        public static WhoEvaluationResult Evaluate(
            decimal canNang,
            decimal chieuCao,
            DateTime ngayDo,
            DateTime? ngaySinh = null,
            string? gioiTinh = "Nam",
            int? thangTuoiExplicit = null)
        {
            var isMale = IsMale(gioiTinh);
            var thangTuoi = ngaySinh.HasValue
                ? CalculateAgeInMonths(ngaySinh.Value, ngayDo)
                : (thangTuoiExplicit.HasValue
                    ? Math.Clamp(thangTuoiExplicit.Value, 0, 60)
                    : 48); // Mặc định 4 tuổi nếu chưa có ngày sinh hoặc tháng tuổi

            var haz = CalculateHaz(chieuCao, thangTuoi, isMale);
            var waz = CalculateWaz(canNang, thangTuoi, isMale);
            var whz = CalculateWhz(canNang, chieuCao, isMale);

            var (codeHaz, klHaz) = ClassifyHaz(haz);
            var (codeWaz, klWaz) = ClassifyWaz(waz);
            var (codeWhz, klWhz) = ClassifyWhz(whz);

            var (trangThai, klTong, canCanThiep, loiKhuyen) = DeriveOverallConclusion(codeHaz, codeWaz, codeWhz, haz, waz, whz);

            return new WhoEvaluationResult
            {
                ThangTuoi = thangTuoi,
                GioiTinh = isMale ? "Nam" : "Nữ",
                CanNang = canNang,
                ChieuCao = chieuCao,
                Haz = Math.Round(haz, 2),
                Waz = Math.Round(waz, 2),
                Whz = Math.Round(whz, 2),
                CodeHaz = codeHaz,
                CodeWaz = codeWaz,
                CodeWhz = codeWhz,
                KetLuanHaz = klHaz,
                KetLuanWaz = klWaz,
                KetLuanWhz = klWhz,
                KetLuanTongThe = klTong,
                TrangThaiTheTrang = trangThai,
                CanCanThiep = canCanThiep,
                LoiKhuyen = loiKhuyen
            };
        }

        #region Tính Z-Score

        public static decimal CalculateHaz(decimal heightCm, int ageMonths, bool isMale)
        {
            var table = isMale ? WhoTables.HazBoys : WhoTables.HazGirls;
            var pt = GetInterpolatedPoint(table, ageMonths);
            return ComputeZScore(heightCm, pt);
        }

        public static decimal CalculateWaz(decimal weightKg, int ageMonths, bool isMale)
        {
            var table = isMale ? WhoTables.WazBoys : WhoTables.WazGirls;
            var pt = GetInterpolatedPoint(table, ageMonths);
            return ComputeZScore(weightKg, pt);
        }

        public static decimal CalculateWhz(decimal weightKg, decimal heightCm, bool isMale)
        {
            var table = isMale ? WhoTables.WhzBoys : WhoTables.WhzGirls;
            var pt = GetInterpolatedPoint(table, heightCm);
            return ComputeZScore(weightKg, pt);
        }

        private static decimal ComputeZScore(decimal value, WhoPoint p)
        {
            if (value == p.Median) return 0m;

            if (value > p.Median)
            {
                if (value <= p.SdPos1)
                {
                    var step = p.SdPos1 - p.Median;
                    return step > 0 ? (value - p.Median) / step : 0m;
                }
                else if (value <= p.SdPos2)
                {
                    var step = p.SdPos2 - p.SdPos1;
                    return step > 0 ? 1m + ((value - p.SdPos1) / step) : 1m;
                }
                else if (value <= p.SdPos3)
                {
                    var step = p.SdPos3 - p.SdPos2;
                    return step > 0 ? 2m + ((value - p.SdPos2) / step) : 2m;
                }
                else
                {
                    // Công thức chuẩn WHO Anthro khi vượt +3 SD:
                    // Final Z = 3 + (Y - SD3pos) / SD23pos (với SD23pos = SD3pos - SD2pos)
                    var step = p.SdPos3 - p.SdPos2;
                    return step > 0 ? 3m + ((value - p.SdPos3) / step) : 3m;
                }
            }
            else
            {
                if (value >= p.SdNeg1)
                {
                    var step = p.Median - p.SdNeg1;
                    return step > 0 ? -((p.Median - value) / step) : 0m;
                }
                else if (value >= p.SdNeg2)
                {
                    var step = p.SdNeg1 - p.SdNeg2;
                    return step > 0 ? -1m - ((p.SdNeg1 - value) / step) : -1m;
                }
                else if (value >= p.SdNeg3)
                {
                    var step = p.SdNeg2 - p.SdNeg3;
                    return step > 0 ? -2m - ((p.SdNeg2 - value) / step) : -2m;
                }
                else
                {
                    // Công thức chuẩn WHO Anthro khi dưới -3 SD:
                    // Final Z = -3 - (SD3neg - Y) / SD23neg (với SD23neg = SD2neg - SD3neg)
                    var step = p.SdNeg2 - p.SdNeg3;
                    return step > 0 ? -3m - ((p.SdNeg3 - value) / step) : -3m;
                }
            }
        }

        public static WhoPoint GetInterpolatedPoint(SortedDictionary<decimal, WhoPoint> table, decimal x)
        {
            var keys = table.Keys.ToList();
            if (x <= keys.First()) return table[keys.First()];
            if (x >= keys.Last()) return table[keys.Last()];

            if (table.TryGetValue(x, out var exact)) return exact;

            // Nội suy tuyến tính giữa 2 mốc lân cận
            var lowerKey = keys.Last(k => k <= x);
            var upperKey = keys.First(k => k > x);
            var lower = table[lowerKey];
            var upper = table[upperKey];
            var factor = (x - lowerKey) / (upperKey - lowerKey);

            return new WhoPoint(
                lower.SdNeg3 + factor * (upper.SdNeg3 - lower.SdNeg3),
                lower.SdNeg2 + factor * (upper.SdNeg2 - lower.SdNeg2),
                lower.SdNeg1 + factor * (upper.SdNeg1 - lower.SdNeg1),
                lower.Median + factor * (upper.Median - lower.Median),
                lower.SdPos1 + factor * (upper.SdPos1 - lower.SdPos1),
                lower.SdPos2 + factor * (upper.SdPos2 - lower.SdPos2),
                lower.SdPos3 + factor * (upper.SdPos3 - lower.SdPos3)
            );
        }

        #endregion

        #region Phân loại & Kết luận WHO

        public static (string code, string label) ClassifyHaz(decimal haz)
        {
            if (haz < -3m) return ("THAP_COI_NANG", "Thấp còi nặng");
            if (haz < -2m) return ("THAP_COI", "Thấp còi");
            if (haz <= 2m) return ("BINH_THUONG", "Bình thường");
            if (haz <= 3m) return ("CAO", "Cao");
            return ("RAT_CAO", "Rất cao");
        }

        public static (string code, string label) ClassifyWaz(decimal waz)
        {
            if (waz < -3m) return ("NHE_CAN_NANG", "Nhẹ cân nặng");
            if (waz < -2m) return ("NHE_CAN", "Nhẹ cân");
            if (waz <= 2m) return ("BINH_THUONG", "Bình thường");
            if (waz <= 3m) return ("THUA_CAN", "Thừa cân");
            return ("BEO_PHI", "Béo phì");
        }

        public static (string code, string label) ClassifyWhz(decimal whz)
        {
            if (whz < -3m) return ("GAY_COM_NANG", "Gầy còm nặng");
            if (whz < -2m) return ("GAY_COM", "Gầy còm");
            if (whz <= 2m) return ("BINH_THUONG", "Bình thường");
            if (whz <= 3m) return ("THUA_CAN", "Thừa cân");
            return ("BEO_PHI", "Béo phì");
        }

        private static (string trangThai, string klTong, bool canCanThiep, string loiKhuyen) DeriveOverallConclusion(
            string codeHaz, string codeWaz, string codeWhz,
            decimal haz, decimal waz, decimal whz)
        {
            // Kiểm tra ngưỡng sinh học bất thường theo chuẩn WHO Anthro (> 5 SD hoặc < -5 SD)
            if (Math.Abs(waz) > 5m || Math.Abs(haz) > 5m || Math.Abs(whz) > 5m)
            {
                return (
                    "CANH_BAO_SO_DO",
                    "Số đo vượt ngưỡng sinh học khả dĩ (> 5 SD theo chuẩn WHO Anthro). Cần kiểm tra lại có bị nhập nhầm số liệu cân nặng/chiều cao không.",
                    true,
                    "Đề nghị giáo viên / nhân viên y tế kiểm tra và đo lại cho trẻ trước khi kết luận thể trạng."
                );
            }

            if (codeWhz == "BEO_PHI" || codeWaz == "BEO_PHI")
            {
                return (
                    "BEO_PHI",
                    "Trẻ béo phì (Z-score > +3 SD). Cần điều chỉnh chế độ ăn giảm tinh bột, nước ngọt có đường và tăng cường vận động.",
                    true,
                    "Nhà trường và phụ huynh cần phối hợp kiểm soát khẩu phần, hạn chế đồ chiên rán, bánh kẹo ngọt; khuyến khích bé tham gia các trò chơi vận động ngoài trời ít nhất 60 phút mỗi ngày."
                );
            }

            if (codeWhz == "THUA_CAN" || codeWaz == "THUA_CAN")
            {
                return (
                    "THUA_CAN",
                    "Trẻ thừa cân (+2 SD < Z-score ≤ +3 SD). Cần theo dõi chế độ dinh dưỡng để tránh phát triển thành béo phì.",
                    true,
                    "Duy trì chế độ ăn giàu chất xơ, tăng rau xanh, trái cây ít ngọt; giảm bớt thức ăn giàu năng lượng và duy trì thói quen tập thể dục nhẹ nhàng hàng ngày."
                );
            }

            if (codeWhz == "GAY_COM_NANG" || codeHaz == "THAP_COI_NANG" || codeWaz == "NHE_CAN_NANG")
            {
                var details = new List<string>();
                if (codeHaz == "THAP_COI_NANG") details.Add("thấp còi nặng");
                if (codeWaz == "NHE_CAN_NANG") details.Add("nhẹ cân nặng");
                if (codeWhz == "GAY_COM_NANG") details.Add("gầy còm nặng");

                return (
                    "SUY_DINH_DUONG_NANG",
                    $"Trẻ có dấu hiệu suy dinh dưỡng nặng ({string.Join(", ", details)}). Cần can thiệp y tế và dinh dưỡng tăng cường.",
                    true,
                    "Cần đưa trẻ đến khám chuyên khoa dinh dưỡng/y tế; bổ sung vi chất dinh dưỡng điều trị và theo dõi sát cân nặng/chiều cao hàng tuần."
                );
            }

            if (codeWhz == "GAY_COM" || codeHaz == "THAP_COI" || codeWaz == "NHE_CAN")
            {
                var details = new List<string>();
                if (codeHaz == "THAP_COI") details.Add("thấp còi");
                if (codeWaz == "NHE_CAN") details.Add("nhẹ cân");
                if (codeWhz == "GAY_COM") details.Add("gầy còm");

                var detailStr = string.Join(", ", details);
                var trangThai = codeWhz == "GAY_COM" ? "GAY_COM" : (codeHaz == "THAP_COI" ? "THAP_COI" : "NHE_CAN");

                return (
                    trangThai,
                    $"Trẻ có dấu hiệu suy dinh dưỡng (thể {detailStr}). Cần can thiệp chế độ dinh dưỡng và theo dõi sát.",
                    true,
                    "Tăng cường bổ sung vi chất dinh dưỡng (Kẽm, Canxi, Vitamin D); bổ sung bữa phụ giàu năng lượng và đạm dễ tiêu hóa; tham vấn bác sĩ dinh dưỡng nếu thể trạng kéo dài."
                );
            }

            return (
                "BINH_THUONG",
                "Thể trạng bé phát triển bình thường theo chuẩn Tổ chức Y tế Thế giới (WHO 2006).",
                false,
                "Tiếp tục duy trì thực đơn dinh dưỡng đầy đủ 4 nhóm chất và chế độ sinh hoạt, nghỉ ngơi khoa học hiện tại."
            );
        }

        #endregion

        #region Dữ liệu Đường cong WHO (Charts)

        public static List<WhoChartCurvePoint> GetHazReferenceCurve(bool isMale)
        {
            var table = isMale ? WhoTables.HazBoys : WhoTables.HazGirls;
            return table.Select(kv => new WhoChartCurvePoint
            {
                X = kv.Key,
                SdNeg3 = kv.Value.SdNeg3,
                SdNeg2 = kv.Value.SdNeg2,
                SdNeg1 = kv.Value.SdNeg1,
                Median = kv.Value.Median,
                SdPos1 = kv.Value.SdPos1,
                SdPos2 = kv.Value.SdPos2,
                SdPos3 = kv.Value.SdPos3
            }).ToList();
        }

        public static List<WhoChartCurvePoint> GetWazReferenceCurve(bool isMale)
        {
            var table = isMale ? WhoTables.WazBoys : WhoTables.WazGirls;
            return table.Select(kv => new WhoChartCurvePoint
            {
                X = kv.Key,
                SdNeg3 = kv.Value.SdNeg3,
                SdNeg2 = kv.Value.SdNeg2,
                SdNeg1 = kv.Value.SdNeg1,
                Median = kv.Value.Median,
                SdPos1 = kv.Value.SdPos1,
                SdPos2 = kv.Value.SdPos2,
                SdPos3 = kv.Value.SdPos3
            }).ToList();
        }

        public static List<WhoChartCurvePoint> GetWhzReferenceCurve(bool isMale)
        {
            var table = isMale ? WhoTables.WhzBoys : WhoTables.WhzGirls;
            return table.Select(kv => new WhoChartCurvePoint
            {
                X = kv.Key,
                SdNeg3 = kv.Value.SdNeg3,
                SdNeg2 = kv.Value.SdNeg2,
                SdNeg1 = kv.Value.SdNeg1,
                Median = kv.Value.Median,
                SdPos1 = kv.Value.SdPos1,
                SdPos2 = kv.Value.SdPos2,
                SdPos3 = kv.Value.SdPos3
            }).ToList();
        }

        #endregion
    }

    /// <summary>
    /// Dữ liệu số liệu phân vị chính thức WHO 2006 (0 - 60 tháng tuổi)
    /// </summary>
    internal static class WhoTables
    {
        // ─────────────────────────────────────────────────────────────────────
        // 1. HAZ: Height-for-age (0 to 60 months)
        // ─────────────────────────────────────────────────────────────────────
        public static readonly SortedDictionary<decimal, WhoPoint> HazBoys = new()
        {
            { 0,  new(44.2m, 46.1m, 48.0m, 49.9m, 51.8m, 53.7m, 55.6m) },
            { 6,  new(61.2m, 63.3m, 65.5m, 67.6m, 69.8m, 71.9m, 74.0m) },
            { 12, new(68.6m, 71.0m, 73.4m, 75.7m, 78.1m, 80.5m, 82.9m) },
            { 18, new(74.2m, 76.9m, 79.6m, 82.3m, 85.0m, 87.7m, 90.4m) },
            { 24, new(79.9m, 82.5m, 85.1m, 87.8m, 90.4m, 93.2m, 95.8m) },
            { 30, new(84.1m, 87.1m, 90.0m, 92.9m, 95.8m, 98.7m, 101.6m) },
            { 36, new(87.7m, 90.5m, 93.3m, 96.1m, 99.0m, 101.8m, 104.6m) },
            { 42, new(91.2m, 94.1m, 97.0m, 99.9m, 102.8m, 105.7m, 108.6m) },
            { 48, new(94.3m, 97.3m, 100.3m, 103.3m, 106.3m, 109.4m, 112.4m) },
            { 54, new(97.5m, 100.6m, 103.7m, 106.8m, 109.9m, 113.1m, 116.2m) },
            { 60, new(100.5m, 103.7m, 106.9m, 110.0m, 113.2m, 116.3m, 119.5m) }
        };

        public static readonly SortedDictionary<decimal, WhoPoint> HazGirls = new()
        {
            { 0,  new(43.6m, 45.4m, 47.3m, 49.1m, 51.0m, 52.9m, 54.7m) },
            { 6,  new(59.5m, 61.5m, 63.6m, 65.7m, 67.8m, 69.9m, 71.9m) },
            { 12, new(66.3m, 68.9m, 71.4m, 74.0m, 76.6m, 79.2m, 81.7m) },
            { 18, new(72.4m, 75.2m, 78.0m, 80.7m, 83.5m, 86.2m, 89.0m) },
            { 24, new(78.1m, 80.9m, 83.6m, 86.4m, 89.1m, 91.9m, 94.7m) },
            { 30, new(82.8m, 85.8m, 88.8m, 91.7m, 94.7m, 97.7m, 100.6m) },
            { 36, new(86.3m, 89.2m, 92.1m, 95.1m, 98.1m, 101.0m, 104.0m) },
            { 42, new(89.9m, 92.9m, 95.9m, 99.0m, 102.0m, 105.1m, 108.1m) },
            { 48, new(93.2m, 96.4m, 99.6m, 102.7m, 105.9m, 109.0m, 112.1m) },
            { 54, new(96.3m, 99.6m, 102.9m, 106.1m, 109.4m, 112.7m, 115.9m) },
            { 60, new(99.3m, 102.7m, 106.0m, 109.4m, 112.8m, 116.1m, 119.5m) }
        };

        // ─────────────────────────────────────────────────────────────────────
        // 2. WAZ: Weight-for-age (0 to 60 months)
        // ─────────────────────────────────────────────────────────────────────
        public static readonly SortedDictionary<decimal, WhoPoint> WazBoys = new()
        {
            { 0,  new(2.1m, 2.5m, 2.9m, 3.3m, 3.9m, 4.4m, 5.0m) },
            { 6,  new(5.9m, 6.4m, 7.1m, 7.9m, 8.8m, 9.8m, 10.9m) },
            { 12, new(6.9m, 7.7m, 8.6m, 9.6m, 10.8m, 12.0m, 13.3m) },
            { 18, new(7.8m, 8.8m, 9.8m, 10.9m, 12.2m, 13.7m, 15.3m) },
            { 24, new(8.6m, 9.7m, 10.8m, 12.2m, 13.6m, 15.3m, 17.1m) },
            { 30, new(9.4m, 10.5m, 11.8m, 13.3m, 15.0m, 16.9m, 19.0m) },
            { 36, new(10.0m, 11.3m, 12.7m, 14.3m, 16.2m, 18.3m, 20.7m) },
            { 42, new(10.6m, 12.0m, 13.6m, 15.3m, 17.4m, 19.7m, 22.4m) },
            { 48, new(11.2m, 12.7m, 14.4m, 16.3m, 18.6m, 21.2m, 24.2m) },
            { 54, new(11.8m, 13.4m, 15.2m, 17.3m, 19.8m, 22.7m, 26.0m) },
            { 60, new(12.4m, 14.1m, 16.0m, 18.3m, 21.0m, 24.2m, 27.9m) }
        };

        public static readonly SortedDictionary<decimal, WhoPoint> WazGirls = new()
        {
            { 0,  new(2.0m, 2.4m, 2.8m, 3.2m, 3.7m, 4.2m, 4.8m) },
            { 6,  new(5.3m, 5.8m, 6.5m, 7.3m, 8.2m, 9.3m, 10.4m) },
            { 12, new(6.3m, 7.0m, 7.9m, 8.9m, 10.1m, 11.5m, 12.9m) },
            { 18, new(7.2m, 8.1m, 9.1m, 10.2m, 11.6m, 13.2m, 14.9m) },
            { 24, new(8.1m, 9.0m, 10.2m, 11.5m, 13.0m, 14.8m, 16.8m) },
            { 30, new(8.9m, 10.0m, 11.2m, 12.7m, 14.4m, 16.5m, 18.8m) },
            { 36, new(9.6m, 10.8m, 12.2m, 13.9m, 15.8m, 18.1m, 20.8m) },
            { 42, new(10.3m, 11.6m, 13.1m, 15.0m, 17.2m, 19.8m, 22.9m) },
            { 48, new(10.9m, 12.3m, 14.0m, 16.1m, 18.5m, 21.5m, 25.0m) },
            { 54, new(11.5m, 13.0m, 14.9m, 17.2m, 19.9m, 23.2m, 27.1m) },
            { 60, new(12.1m, 13.7m, 15.8m, 18.2m, 21.2m, 24.9m, 29.2m) }
        };

        // ─────────────────────────────────────────────────────────────────────
        // 3. WHZ: Weight-for-height (65 to 120 cm)
        // ─────────────────────────────────────────────────────────────────────
        public static readonly SortedDictionary<decimal, WhoPoint> WhzBoys = new()
        {
            { 65,  new(5.9m, 6.3m, 6.9m, 7.4m, 8.1m, 8.8m, 9.6m) },
            { 70,  new(6.8m, 7.4m, 8.0m, 8.6m, 9.3m, 10.1m, 11.0m) },
            { 75,  new(7.6m, 8.2m, 8.8m, 9.5m, 10.4m, 11.3m, 12.3m) },
            { 80,  new(8.2m, 8.9m, 9.6m, 10.4m, 11.3m, 12.3m, 13.4m) },
            { 85,  new(9.1m, 9.8m, 10.6m, 11.5m, 12.4m, 13.6m, 14.8m) },
            { 90,  new(10.0m, 10.8m, 11.7m, 12.6m, 13.7m, 15.0m, 16.5m) },
            { 95,  new(11.0m, 11.8m, 12.8m, 13.9m, 15.1m, 16.5m, 18.2m) },
            { 100, new(12.0m, 13.0m, 14.0m, 15.2m, 16.6m, 18.2m, 20.2m) },
            { 105, new(13.1m, 14.2m, 15.4m, 16.7m, 18.3m, 20.2m, 22.4m) },
            { 110, new(14.2m, 15.5m, 16.8m, 18.3m, 20.1m, 22.3m, 24.9m) },
            { 115, new(15.5m, 17.0m, 18.5m, 20.2m, 22.2m, 24.7m, 27.7m) },
            { 120, new(17.0m, 18.6m, 20.3m, 22.1m, 24.4m, 27.3m, 30.7m) }
        };

        public static readonly SortedDictionary<decimal, WhoPoint> WhzGirls = new()
        {
            { 65,  new(5.5m, 5.9m, 6.5m, 7.0m, 7.7m, 8.4m, 9.2m) },
            { 70,  new(6.3m, 6.9m, 7.5m, 8.1m, 8.8m, 9.6m, 10.5m) },
            { 75,  new(7.1m, 7.7m, 8.3m, 9.0m, 9.8m, 10.7m, 11.7m) },
            { 80,  new(7.7m, 8.4m, 9.1m, 9.9m, 10.7m, 11.8m, 13.0m) },
            { 85,  new(8.5m, 9.2m, 10.0m, 11.0m, 12.0m, 13.2m, 14.5m) },
            { 90,  new(9.5m, 10.3m, 11.2m, 12.2m, 13.3m, 14.7m, 16.3m) },
            { 95,  new(10.4m, 11.3m, 12.3m, 13.5m, 14.7m, 16.3m, 18.1m) },
            { 100, new(11.4m, 12.5m, 13.6m, 14.8m, 16.2m, 18.0m, 20.1m) },
            { 105, new(12.5m, 13.7m, 15.0m, 16.3m, 18.0m, 20.0m, 22.5m) },
            { 110, new(13.7m, 15.0m, 16.4m, 17.9m, 19.8m, 22.1m, 25.0m) },
            { 115, new(15.0m, 16.5m, 18.1m, 19.8m, 22.0m, 24.7m, 28.0m) },
            { 120, new(16.4m, 18.1m, 19.9m, 21.8m, 24.3m, 27.5m, 31.4m) }
        };
    }
}
