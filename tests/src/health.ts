import { api, normalizeList } from "./client";

export interface HealthRecord {
  id?: string;
  hocSinhId: string;
  ngayDo: string;
  chieuCao: number; // in cm
  canNang: number;  // in kg
  vongDau?: number;
  vongNguc?: number;
  bmi?: number;
  tinhTrangDinhDuong?: string;
  canCanThiep?: boolean;
}

export type NutritionalStatus =
  | "BINH_THUONG"
  | "THAP_COI"
  | "NHE_CAN"
  | "GAY_COM"
  | "NGUY_CO_THUA_CAN"
  | "THUA_CAN"
  | "BEO_PHI"
  | "DU_LIEU_KHONG_HOP_LE";

/**
 * Tính chỉ số BMI (Body Mass Index) = Cân nặng (kg) / (Chiều cao (m) ^ 2)
 */
export function calculateBmi(weightKg: number, heightCm: number): number {
  if (weightKg <= 0 || heightCm <= 0) {
    return 0;
  }
  const heightM = heightCm / 100;
  const bmi = weightKg / (heightM * heightM);
  return Math.round(bmi * 100) / 100;
}

/**
 * Đánh giá thể trạng dinh dưỡng trẻ mầm non dựa trên Z-score chuẩn WHO
 */
export function evaluateGrowthStatus(params: {
  ageMonths: number;
  gender: "male" | "female" | string;
  heightCm: number;
  weightKg: number;
  haz?: number; // Height-for-Age Z-score
  waz?: number; // Weight-for-Age Z-score
  whz?: number; // Weight-for-Height Z-score
}): {
  bmi: number;
  status: NutritionalStatus;
  statusLabel: string;
  needsIntervention: boolean;
  recommendations: string[];
} {
  const { heightCm, weightKg, haz = 0, waz = 0, whz = 0 } = params;

  if (heightCm <= 0 || weightKg <= 0) {
    return {
      bmi: 0,
      status: "DU_LIEU_KHONG_HOP_LE",
      statusLabel: "Dữ liệu thể chất không hợp lệ",
      needsIntervention: true,
      recommendations: ["Cần đo lại chiều cao và cân nặng của trẻ."],
    };
  }

  const bmi = calculateBmi(weightKg, heightCm);
  const recommendations: string[] = [];

  let status: NutritionalStatus = "BINH_THUONG";
  let statusLabel = "Phát triển bình thường";
  let needsIntervention = false;

  // WHO Standards logic:
  // HAZ < -2: Thấp còi (Stunted)
  // WAZ < -2: Nhẹ cân (Underweight)
  // WHZ < -2: Gầy còm (Wasted)
  // WHZ > +3: Béo phì (Obese)
  // WHZ > +2: Thừa cân (Overweight)
  // WHZ > +1: Nguy cơ thừa cân (Risk of overweight)

  if (whz > 3 || (bmi >= 21 && params.ageMonths >= 24)) {
    status = "BEO_PHI";
    statusLabel = "Béo phì";
    needsIntervention = true;
    recommendations.push("Giảm khẩu phần đường, chất béo; tăng cường vận động thể chất.");
  } else if (whz > 2 || (bmi >= 19 && params.ageMonths >= 24)) {
    status = "THUA_CAN";
    statusLabel = "Thừa cân";
    needsIntervention = true;
    recommendations.push("Theo dõi sát khẩu phần ăn; hạn chế đồ ngọt và ăn vặt.");
  } else if (whz > 1) {
    status = "NGUY_CO_THUA_CAN";
    statusLabel = "Nguy cơ thừa cân";
    needsIntervention = false;
    recommendations.push("Duy trì chế độ ăn cân bằng, bổ sung nhiều rau xanh.");
  } else if (whz < -2 || waz < -2) {
    if (haz < -2) {
      status = "THAP_COI";
      statusLabel = "Suy dinh dưỡng thể thấp còi";
    } else {
      status = "NHE_CAN";
      statusLabel = "Suy dinh dưỡng thể nhẹ cân";
    }
    needsIntervention = true;
    recommendations.push("Cần can thiệp chế độ dinh dưỡng giàu năng lượng và vi chất.");
  }

  return {
    bmi,
    status,
    statusLabel,
    needsIntervention,
    recommendations,
  };
}

/**
 * Lấy lịch sử hồ sơ sức khỏe từ API
 */
export async function getHealthRecords(studentId: string): Promise<HealthRecord[]> {
  try {
    const raw = await api.get<any>(
      "health",
      `/api/suc-khoe/hoc-sinh/${encodeURIComponent(studentId)}`
    );
    return normalizeList<HealthRecord>(raw);
  } catch {
    return [];
  }
}
