export type MedicationStatus =
  | "CHO_TIEP_NHAN"
  | "DA_TIEP_NHAN"
  | "DA_CHO_UONG"
  | "SU_CO";

export interface MedicationItem {
  id: string;
  hocSinhId: string;
  phuHuynhId?: string;
  tenThuoc: string;
  lieuLuong: string;
  gioUongDuKien: string; // HH:mm
  ngayUong: string;      // YYYY-MM-DD
  loiNhan?: string;
  trangThai: MedicationStatus;
  giaoVienXacNhan?: string;
  gioUongThucTe?: string;
  ghiChuGiaoVien?: string;
}

export type SpecialConditionType =
  | "TIM_MACH"
  | "THAN_KINH_CO_GIAT"
  | "HEN_SUYEN"
  | "DI_UNG"
  | "KHAC";

export interface SpecialConditionItem {
  id: string;
  hocSinhId: string;
  loaiBenh: SpecialConditionType;
  tenBenh: string;
  mucDoNguyHiem: number; // 1: Nhẹ, 2: Cần lưu ý, 3: Nguy hiểm cấp cứu
  phacDoSoCuu?: string;
  soDienThoaiKhanCap?: string;
}

/**
 * Kiểm tra tính hợp lệ của việc chuyển đổi trạng thái đơn thuốc
 */
export function canTransitionMedicationStatus(
  currentStatus: MedicationStatus,
  nextStatus: MedicationStatus
): { allowed: boolean; reason?: string } {
  if (currentStatus === nextStatus) {
    return { allowed: true };
  }

  const validTransitions: Record<MedicationStatus, MedicationStatus[]> = {
    CHO_TIEP_NHAN: ["DA_TIEP_NHAN", "SU_CO"],
    DA_TIEP_NHAN: ["DA_CHO_UONG", "SU_CO"],
    DA_CHO_UONG: [], // Đã cho uống thành công thì không thể đổi lại trạng thái tiếp nhận
    SU_CO: ["DA_TIEP_NHAN"], // Cho phép xử lý lại sau sự cố
  };

  const allowedNext = validTransitions[currentStatus] || [];
  if (allowedNext.includes(nextStatus)) {
    return { allowed: true };
  }

  return {
    allowed: false,
    reason: `Không thể chuyển trạng thái từ '${currentStatus}' sang '${nextStatus}'`,
  };
}

/**
 * Đánh giá mức độ ưu tiên cấp cứu bệnh lý đặc biệt
 */
export function triageSpecialCondition(condition: SpecialConditionItem): {
  isCritical: boolean;
  priorityScore: number;
  alertColor: "red" | "orange" | "yellow" | "gray";
} {
  const level = Number(condition.mucDoNguyHiem) || 1;
  const isHeartOrSeizure =
    condition.loaiBenh === "TIM_MACH" ||
    condition.loaiBenh === "THAN_KINH_CO_GIAT" ||
    condition.loaiBenh === "HEN_SUYEN";

  if (level >= 3 || (level >= 2 && isHeartOrSeizure)) {
    return {
      isCritical: true,
      priorityScore: 10,
      alertColor: "red",
    };
  }

  if (level === 2) {
    return {
      isCritical: false,
      priorityScore: 5,
      alertColor: "orange",
    };
  }

  return {
    isCritical: false,
    priorityScore: 1,
    alertColor: "yellow",
  };
}
