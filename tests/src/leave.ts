import { api, normalizeList } from "./client";

export interface LeaveRequest {
  id: string;
  childId: string;
  childName?: string;
  parentId?: string;
  fromDate: string; // YYYY-MM-DD
  toDate: string;   // YYYY-MM-DD
  reason: string;
  status: "Pending" | "Approved" | "Rejected";
  note?: string;
  reviewedBy?: string;
  reviewedAt?: string;
}

export interface SubmitLeaveInput {
  childId: string;
  fromDate: string;
  toDate: string;
  reason: string;
}

/**
 * Kiểm tra tính hợp lệ của đơn xin nghỉ học
 */
export function validateLeaveRequest(input: Partial<SubmitLeaveInput>): {
  isValid: boolean;
  errors: string[];
  totalDays: number;
} {
  const errors: string[] = [];
  let totalDays = 0;

  if (!input.childId || input.childId.trim().length === 0) {
    errors.push("Mã học sinh không được để trống");
  }

  if (!input.reason || input.reason.trim().length < 5) {
    errors.push("Lý do xin nghỉ phải từ 5 ký tự trở lên");
  }

  const dateRegex = /^\d{4}-\d{2}-\d{2}$/;
  if (!input.fromDate || !dateRegex.test(input.fromDate)) {
    errors.push("Ngày bắt đầu không hợp lệ (YYYY-MM-DD)");
  }
  if (!input.toDate || !dateRegex.test(input.toDate)) {
    errors.push("Ngày kết thúc không hợp lệ (YYYY-MM-DD)");
  }

  if (input.fromDate && input.toDate && dateRegex.test(input.fromDate) && dateRegex.test(input.toDate)) {
    const fromTime = new Date(input.fromDate).getTime();
    const toTime = new Date(input.toDate).getTime();

    if (fromTime > toTime) {
      errors.push("Ngày bắt đầu không thể sau ngày kết thúc");
    } else {
      const diffMs = toTime - fromTime;
      totalDays = Math.round(diffMs / (1000 * 60 * 60 * 24)) + 1;
      if (totalDays > 30) {
        errors.push("Thời gian xin nghỉ không được vượt quá 30 ngày liên tục");
      }
    }
  }

  return {
    isValid: errors.length === 0,
    errors,
    totalDays,
  };
}

/**
 * Lấy danh sách đơn nghỉ phép
 */
export async function getLeaves(params?: {
  status?: string;
  childId?: string;
}): Promise<LeaveRequest[]> {
  try {
    const q = new URLSearchParams();
    if (params?.status) q.set("status", params.status);
    const qs = q.toString() ? `?${q.toString()}` : "";
    const res = await api.get<any>("leave", `/api/leaves${qs}`);
    let list = normalizeList<LeaveRequest>(res);
    if (params?.childId) {
      list = list.filter(
        (x) => String(x.childId).toLowerCase() === String(params.childId).toLowerCase()
      );
    }
    return list;
  } catch {
    return [];
  }
}
