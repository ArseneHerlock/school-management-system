export type ReportType =
  | "MONTHLY"
  | "SEMESTER_1"
  | "SEMESTER_2"
  | "YEAR_END"
  | "ATTENDANCE"
  | "NUTRITION_BOARDING"
  | "HEALTH_GROWTH";

export interface StudentBoardingRecord {
  childId: string;
  childName: string;
  gender: string;
  totalDays: number;
  presentDays: number;
  excusedDays: number;
  unexcusedDays: number;
  mealUnitPrice: number;
}

export interface BoardingRefundCalculation {
  childId: string;
  childName: string;
  refundDays: number;
  mealUnitPrice: number;
  totalRefundAmount: number;
}

/**
 * Tính tiền hoàn trả ăn bán trú cho học sinh nghỉ có phép
 */
export function calculateBoardingRefund(
  student: StudentBoardingRecord
): BoardingRefundCalculation {
  const refundDays = Math.max(0, student.excusedDays || 0);
  const unitPrice = Math.max(0, student.mealUnitPrice || 0);
  const totalRefundAmount = refundDays * unitPrice;

  return {
    childId: student.childId,
    childName: student.childName,
    refundDays,
    mealUnitPrice: unitPrice,
    totalRefundAmount,
  };
}

/**
 * Tính tổng hợp số liệu báo cáo dinh dưỡng bán trú cả lớp
 */
export function aggregateClassBoardingMetrics(students: StudentBoardingRecord[]): {
  totalStudents: number;
  totalMealsServed: number;
  totalRefundDays: number;
  totalRefundAmount: number;
} {
  if (!students || students.length === 0) {
    return {
      totalStudents: 0,
      totalMealsServed: 0,
      totalRefundDays: 0,
      totalRefundAmount: 0,
    };
  }

  let totalMealsServed = 0;
  let totalRefundDays = 0;
  let totalRefundAmount = 0;

  for (const s of students) {
    const refund = calculateBoardingRefund(s);
    totalMealsServed += Math.max(0, s.presentDays || 0);
    totalRefundDays += refund.refundDays;
    totalRefundAmount += refund.totalRefundAmount;
  }

  return {
    totalStudents: students.length,
    totalMealsServed,
    totalRefundDays,
    totalRefundAmount,
  };
}
