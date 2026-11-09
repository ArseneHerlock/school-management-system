import { describe, it, expect } from "vitest";
import {
  calculateBoardingRefund,
  aggregateClassBoardingMetrics,
  StudentBoardingRecord,
} from "./classReports";

describe("TC-REP: Class Reports & Boarding Refund Calculations Suite", () => {
  describe("Individual Student Boarding Refund Calculation", () => {
    it("TC-REP-001: should calculate boarding meal refund accurately for excused absence days", () => {
      const student: StudentBoardingRecord = {
        childId: "HS-01",
        childName: "Bé Nguyễn Bảo Nam",
        gender: "Nam",
        totalDays: 22,
        presentDays: 18,
        excusedDays: 4,
        unexcusedDays: 0,
        mealUnitPrice: 40000,
      };

      const refund = calculateBoardingRefund(student);
      expect(refund.refundDays).toBe(4);
      expect(refund.mealUnitPrice).toBe(40000);
      expect(refund.totalRefundAmount).toBe(160000); // 4 * 40,000 = 160,000 VND
    });

    it("TC-REP-002: should return 0 refund when student has 0 excused absence days", () => {
      const student: StudentBoardingRecord = {
        childId: "HS-02",
        childName: "Bé Lê Mai",
        gender: "Nữ",
        totalDays: 22,
        presentDays: 22,
        excusedDays: 0,
        unexcusedDays: 0,
        mealUnitPrice: 40000,
      };

      const refund = calculateBoardingRefund(student);
      expect(refund.refundDays).toBe(0);
      expect(refund.totalRefundAmount).toBe(0);
    });

    it("TC-REP-003: should not refund for unexcused absence days", () => {
      const student: StudentBoardingRecord = {
        childId: "HS-03",
        childName: "Bé Phạm Hùng",
        gender: "Nam",
        totalDays: 22,
        presentDays: 17,
        excusedDays: 0,
        unexcusedDays: 5, // Unexcused -> no refund
        mealUnitPrice: 40000,
      };

      const refund = calculateBoardingRefund(student);
      expect(refund.totalRefundAmount).toBe(0);
    });
  });

  describe("Class-wide Boarding Metrics Aggregation", () => {
    it("TC-REP-004: should return zeros for empty students list", () => {
      const metrics = aggregateClassBoardingMetrics([]);
      expect(metrics).toEqual({
        totalStudents: 0,
        totalMealsServed: 0,
        totalRefundDays: 0,
        totalRefundAmount: 0,
      });
    });

    it("TC-REP-005: should aggregate total meals served and total refunds across entire class", () => {
      const students: StudentBoardingRecord[] = [
        {
          childId: "HS-01",
          childName: "Bé A",
          gender: "Nam",
          totalDays: 20,
          presentDays: 18,
          excusedDays: 2,
          unexcusedDays: 0,
          mealUnitPrice: 35000, // Refund 70,000
        },
        {
          childId: "HS-02",
          childName: "Bé B",
          gender: "Nữ",
          totalDays: 20,
          presentDays: 20,
          excusedDays: 0,
          unexcusedDays: 0,
          mealUnitPrice: 35000, // Refund 0
        },
        {
          childId: "HS-03",
          childName: "Bé C",
          gender: "Nam",
          totalDays: 20,
          presentDays: 15,
          excusedDays: 5,
          unexcusedDays: 0,
          mealUnitPrice: 35000, // Refund 175,000
        },
      ];

      const metrics = aggregateClassBoardingMetrics(students);
      expect(metrics.totalStudents).toBe(3);
      expect(metrics.totalMealsServed).toBe(53); // 18 + 20 + 15
      expect(metrics.totalRefundDays).toBe(7);   // 2 + 0 + 5
      expect(metrics.totalRefundAmount).toBe(245000); // 70,000 + 175,000
    });
  });
});
