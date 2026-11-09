import { api, normalizeList } from "./client";

export interface AttendanceRecord {
  id?: string;
  hocSinhId: string;
  ngay: string; // YYYY-MM-DD
  trangThai: "Có mặt" | "Vắng có phép" | "Vắng không phép" | "Đi muộn" | string;
  ghiChu?: string;
  gioDen?: string | null;
  gioVe?: string | null;
  nguoiDiemDanhId?: string;
}

export interface AttendanceSummary {
  total: number;
  present: number;
  absentWithPermission: number;
  absentWithoutPermission: number;
  late: number;
  attendanceRate: number; // Percentage 0 - 100
}

/**
 * Tính toán số liệu thống kê điểm danh
 */
export function calculateAttendanceSummary(records: AttendanceRecord[]): AttendanceSummary {
  const total = records.length;
  if (total === 0) {
    return {
      total: 0,
      present: 0,
      absentWithPermission: 0,
      absentWithoutPermission: 0,
      late: 0,
      attendanceRate: 0,
    };
  }

  let present = 0;
  let absentWithPermission = 0;
  let absentWithoutPermission = 0;
  let late = 0;

  for (const r of records) {
    const status = (r.trangThai || "").trim().toLowerCase();
    if (status === "có mặt" || status === "co mat" || status === "present") {
      present++;
    } else if (
      status === "vắng có phép" ||
      status === "vang co phep" ||
      status === "excused"
    ) {
      absentWithPermission++;
    } else if (
      status === "vắng không phép" ||
      status === "vang khong phep" ||
      status === "unexcused"
    ) {
      absentWithoutPermission++;
    } else if (status === "đi muộn" || status === "di muon" || status === "late") {
      late++;
      present++; // Đi muộn vẫn tính là có mặt một phần
    } else {
      absentWithoutPermission++;
    }
  }

  const attendanceRate = Math.round((present / total) * 10000) / 100;

  return {
    total,
    present,
    absentWithPermission,
    absentWithoutPermission,
    late,
    attendanceRate,
  };
}

/**
 * Kiểm tra tính hợp lệ của dữ liệu điểm danh
 */
export function validateAttendanceRecord(record: Partial<AttendanceRecord>): {
  isValid: boolean;
  errors: string[];
} {
  const errors: string[] = [];

  if (!record.hocSinhId || record.hocSinhId.trim().length === 0) {
    errors.push("Mã học sinh không được để trống");
  }

  if (!record.ngay || !/^\d{4}-\d{2}-\d{2}$/.test(record.ngay.trim())) {
    errors.push("Ngày điểm danh không hợp lệ (định dạng chuẩn YYYY-MM-DD)");
  }

  const validStatuses = ["Có mặt", "Vắng có phép", "Vắng không phép", "Đi muộn"];
  if (!record.trangThai || !validStatuses.includes(record.trangThai.trim())) {
    errors.push("Trạng thái điểm danh không hợp lệ");
  }

  if (record.gioDen && record.gioVe) {
    if (record.gioDen > record.gioVe) {
      errors.push("Giờ đến không thể sau giờ về");
    }
  }

  return {
    isValid: errors.length === 0,
    errors,
  };
}

/**
 * Lấy danh sách điểm danh từ API
 */
export async function getAllAttendances(params?: {
  month?: number;
  year?: number;
  from?: string;
  to?: string;
}): Promise<AttendanceRecord[]> {
  try {
    const query = new URLSearchParams();
    if (params?.month) query.set("month", String(params.month));
    if (params?.year) query.set("year", String(params.year));
    if (params?.from) query.set("from", params.from);
    if (params?.to) query.set("to", params.to);

    const qs = query.toString();
    const endpoint = `/api/DiemDanh${qs ? `?${qs}` : ""}`;
    const rawResponse = await api.get<any>("attendance", endpoint);
    return normalizeList<AttendanceRecord>(rawResponse);
  } catch {
    return [];
  }
}
