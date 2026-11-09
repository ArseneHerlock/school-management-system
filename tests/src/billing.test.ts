import { describe, it, expect } from "vitest";
import {
  calculateInvoice,
  calculatePaymentBalance,
  ChargeType,
  ChargeTypeLabels,
  InvoiceItemDetail,
} from "./billing";

describe("TC-BIL: Billing, Invoicing & Payment Suite", () => {
  describe("Charge Type Configuration", () => {
    it("TC-BIL-001: should have correct labels for all charge types", () => {
      expect(ChargeTypeLabels[ChargeType.Tuition]).toBe("Học phí chính khóa");
      expect(ChargeTypeLabels[ChargeType.Meal]).toBe("Tiền ăn bán trú");
      expect(ChargeTypeLabels[ChargeType.Transportation]).toBe("Xe đưa đón");
      expect(ChargeTypeLabels[ChargeType.ExtendedCare]).toBe("Trông muộn / Ngoại khóa");
      expect(ChargeTypeLabels[ChargeType.Activity]).toBe("Hoạt động dã ngoại / sự kiện");
      expect(ChargeTypeLabels[ChargeType.OtherService]).toBe(
        "Khoản thu khác (Bảo hiểm, Đồng phục...)"
      );
    });
  });

  describe("Invoice Calculation & Discount Logic", () => {
    it("TC-BIL-002: should return 0 totals for empty invoice items list", () => {
      const result = calculateInvoice([]);
      expect(result).toEqual({
        subtotal: 0,
        totalDiscount: 0,
        totalAmount: 0,
        isEligibleForExemption: false,
      });
    });

    it("TC-BIL-003: should calculate standard subtotal without any discounts", () => {
      const items: InvoiceItemDetail[] = [
        { feeId: "F1", description: "Học phí", quantity: 1, unitPrice: 3000000 },
        { feeId: "F2", description: "Tiền ăn 20 ngày", quantity: 20, unitPrice: 40000 },
      ];
      const result = calculateInvoice(items, 0);
      expect(result.subtotal).toBe(3800000);
      expect(result.totalDiscount).toBe(0);
      expect(result.totalAmount).toBe(3800000);
      expect(result.isEligibleForExemption).toBe(false);
    });

    it("TC-BIL-004: should apply item-level discounts accurately", () => {
      const items: InvoiceItemDetail[] = [
        {
          feeId: "F1",
          description: "Học phí (giảm 20% con thứ 2)",
          quantity: 1,
          unitPrice: 3000000,
          discountPercent: 20,
        },
      ];
      const result = calculateInvoice(items, 0);
      expect(result.subtotal).toBe(3000000);
      expect(result.totalDiscount).toBe(600000);
      expect(result.totalAmount).toBe(2400000);
    });

    it("TC-BIL-005: should combine item-level and global discounts sequentially", () => {
      // Subtotal = 1,000,000
      // Item discount 10% -> 100,000, remaining = 900,000
      // Global discount 10% of remaining 900,000 -> 90,000
      // Total discount = 190,000, final = 810,000
      const items: InvoiceItemDetail[] = [
        {
          feeId: "F1",
          description: "Khoản thu A",
          quantity: 1,
          unitPrice: 1000000,
          discountPercent: 10,
        },
      ];
      const result = calculateInvoice(items, 10);
      expect(result.subtotal).toBe(1000000);
      expect(result.totalDiscount).toBe(190000);
      expect(result.totalAmount).toBe(810000);
    });

    it("TC-BIL-006: should flag exemption when 100% discount applies", () => {
      const items: InvoiceItemDetail[] = [
        {
          feeId: "F1",
          description: "Học bổng toàn phần",
          quantity: 1,
          unitPrice: 5000000,
          discountPercent: 100,
        },
      ];
      const result = calculateInvoice(items, 0);
      expect(result.subtotal).toBe(5000000);
      expect(result.totalDiscount).toBe(5000000);
      expect(result.totalAmount).toBe(0);
      expect(result.isEligibleForExemption).toBe(true);
    });

    it("TC-BIL-007: should clamp invalid discount percentages within 0% - 100%", () => {
      const items: InvoiceItemDetail[] = [
        {
          feeId: "F1",
          description: "Item with negative discount",
          quantity: 1,
          unitPrice: 1000000,
          discountPercent: -50, // Should be clamped to 0
        },
      ];
      // Global discount 150% -> should be clamped to 100%
      const result = calculateInvoice(items, 150);
      expect(result.totalAmount).toBe(0);
      expect(result.totalDiscount).toBe(1000000);
    });

    it("TC-BIL-008: should handle negative quantity or unit price defensively", () => {
      const items: InvoiceItemDetail[] = [
        {
          feeId: "F1",
          description: "Invalid item",
          quantity: -5,
          unitPrice: -20000,
        },
      ];
      const result = calculateInvoice(items);
      expect(result.subtotal).toBe(0);
      expect(result.totalAmount).toBe(0);
    });
  });

  describe("Payment Balance & Status Transitions", () => {
    it("TC-BIL-009: should mark as UNPAID when 0 amount is paid", () => {
      const balance = calculatePaymentBalance(5000000, 0);
      expect(balance.remainingBalance).toBe(5000000);
      expect(balance.paymentStatus).toBe("UNPAID");
    });

    it("TC-BIL-010: should mark as PARTIALLY_PAID when partial amount is received", () => {
      const balance = calculatePaymentBalance(5000000, 2000000);
      expect(balance.remainingBalance).toBe(3000000);
      expect(balance.paymentStatus).toBe("PARTIALLY_PAID");
    });

    it("TC-BIL-011: should mark as PAID when full amount is settled", () => {
      const balance = calculatePaymentBalance(5000000, 5000000);
      expect(balance.remainingBalance).toBe(0);
      expect(balance.paymentStatus).toBe("PAID");
    });

    it("TC-BIL-012: should mark as OVERPAID when paid exceeds total amount", () => {
      const balance = calculatePaymentBalance(5000000, 5500000);
      expect(balance.remainingBalance).toBe(-500000);
      expect(balance.paymentStatus).toBe("OVERPAID");
    });
  });
});
