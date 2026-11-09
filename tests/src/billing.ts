import { api, normalizeList } from "./client";

export enum ChargeType {
  Tuition = 1,
  Meal = 2,
  Transportation = 3,
  ExtendedCare = 4,
  Activity = 5,
  OtherService = 6,
}

export const ChargeTypeLabels: Record<number, string> = {
  1: "Học phí chính khóa",
  2: "Tiền ăn bán trú",
  3: "Xe đưa đón",
  4: "Trông muộn / Ngoại khóa",
  5: "Hoạt động dã ngoại / sự kiện",
  6: "Khoản thu khác (Bảo hiểm, Đồng phục...)",
};

export interface FeeItem {
  id: string;
  name: string;
  description?: string | null;
  chargeType: number;
  amount: number;
  unit: string;
  schoolYear: string;
  isActive: boolean;
  isMandatory?: boolean;
}

export interface InvoiceItemDetail {
  feeId: string;
  description: string;
  quantity: number;
  unitPrice: number;
  discountPercent?: number; // 0 - 100
}

export interface InvoiceCalculationResult {
  subtotal: number;
  totalDiscount: number;
  totalAmount: number;
  isEligibleForExemption: boolean;
}

/**
 * Tính toán hóa đơn học phí bao gồm các khoản giảm giá, số lượng
 */
export function calculateInvoice(
  items: InvoiceItemDetail[],
  globalDiscountPercent: number = 0
): InvoiceCalculationResult {
  if (!items || items.length === 0) {
    return {
      subtotal: 0,
      totalDiscount: 0,
      totalAmount: 0,
      isEligibleForExemption: false,
    };
  }

  // Validate discount bounds
  const clampedGlobalDiscount = Math.max(0, Math.min(100, globalDiscountPercent));

  let subtotal = 0;
  let itemLevelDiscount = 0;

  for (const item of items) {
    const qty = Math.max(0, item.quantity || 0);
    const price = Math.max(0, item.unitPrice || 0);
    const lineTotal = qty * price;
    subtotal += lineTotal;

    const discountRate = Math.max(0, Math.min(100, item.discountPercent || 0));
    const lineDiscount = Math.round((lineTotal * discountRate) / 100);
    itemLevelDiscount += lineDiscount;
  }

  const remainingAfterItemDiscount = Math.max(0, subtotal - itemLevelDiscount);
  const globalDiscountAmount = Math.round(
    (remainingAfterItemDiscount * clampedGlobalDiscount) / 100
  );

  const totalDiscount = itemLevelDiscount + globalDiscountAmount;
  const totalAmount = Math.max(0, subtotal - totalDiscount);

  return {
    subtotal,
    totalDiscount,
    totalAmount,
    isEligibleForExemption: totalAmount === 0 && subtotal > 0,
  };
}

/**
 * Kiểm tra phân bổ thanh toán
 */
export function calculatePaymentBalance(
  totalInvoiceAmount: number,
  paidAmount: number
): {
  remainingBalance: number;
  paymentStatus: "UNPAID" | "PARTIALLY_PAID" | "PAID" | "OVERPAID";
} {
  const invoice = Math.max(0, totalInvoiceAmount || 0);
  const paid = Math.max(0, paidAmount || 0);
  const remaining = invoice - paid;

  if (paid === 0) {
    return { remainingBalance: invoice, paymentStatus: "UNPAID" };
  }
  if (remaining > 0) {
    return { remainingBalance: remaining, paymentStatus: "PARTIALLY_PAID" };
  }
  if (remaining === 0) {
    return { remainingBalance: 0, paymentStatus: "PAID" };
  }
  return { remainingBalance: remaining, paymentStatus: "OVERPAID" };
}

/**
 * Lấy danh sách toàn bộ biểu phí
 */
export async function getAllFees(): Promise<FeeItem[]> {
  try {
    const rawResponse = await api.get<any>("billing", "/api/billing/fees");
    return normalizeList<FeeItem>(rawResponse);
  } catch {
    return [];
  }
}
