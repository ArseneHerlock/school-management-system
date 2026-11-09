import { describe, it, expect } from "vitest";
import { calculateBmi, evaluateGrowthStatus } from "./health";

describe("TC-HEA: Health & WHO Growth Evaluation Suite", () => {
  describe("BMI Calculation", () => {
    it("TC-HEA-001: should calculate standard BMI accurately", () => {
      // 14kg, 95cm (0.95m) -> 14 / (0.95 * 0.95) = 15.512...
      const bmi = calculateBmi(14, 95);
      expect(bmi).toBe(15.51);
    });

    it("TC-HEA-002: should return 0 for zero or negative values", () => {
      expect(calculateBmi(0, 95)).toBe(0);
      expect(calculateBmi(-10, 95)).toBe(0);
      expect(calculateBmi(14, 0)).toBe(0);
      expect(calculateBmi(14, -95)).toBe(0);
    });
  });

  describe("WHO Growth Status Evaluation", () => {
    it("TC-HEA-003: should return invalid status when measurements are non-positive", () => {
      const result = evaluateGrowthStatus({
        ageMonths: 36,
        gender: "male",
        heightCm: -10,
        weightKg: 14,
      });
      expect(result.status).toBe("DU_LIEU_KHONG_HOP_LE");
      expect(result.needsIntervention).toBe(true);
    });

    it("TC-HEA-004: should classify normal growth when Z-scores are within ±1 SD", () => {
      const result = evaluateGrowthStatus({
        ageMonths: 36,
        gender: "female",
        heightCm: 95,
        weightKg: 14,
        haz: 0.2,
        waz: 0.1,
        whz: 0.0,
      });
      expect(result.status).toBe("BINH_THUONG");
      expect(result.needsIntervention).toBe(false);
      expect(result.statusLabel).toBe("Phát triển bình thường");
    });

    it("TC-HEA-005: should detect risk of overweight when WHZ is between 1 and 2", () => {
      const result = evaluateGrowthStatus({
        ageMonths: 48,
        gender: "male",
        heightCm: 102,
        weightKg: 17,
        whz: 1.5,
      });
      expect(result.status).toBe("NGUY_CO_THUA_CAN");
      expect(result.needsIntervention).toBe(false);
    });

    it("TC-HEA-006: should detect overweight when WHZ is > 2", () => {
      const result = evaluateGrowthStatus({
        ageMonths: 48,
        gender: "male",
        heightCm: 102,
        weightKg: 19.5,
        whz: 2.4,
      });
      expect(result.status).toBe("THUA_CAN");
      expect(result.needsIntervention).toBe(true);
    });

    it("TC-HEA-007: should detect obesity when WHZ > 3 or BMI >= 21", () => {
      const result = evaluateGrowthStatus({
        ageMonths: 48,
        gender: "female",
        heightCm: 100,
        weightKg: 22,
        whz: 3.2,
      });
      expect(result.status).toBe("BEO_PHI");
      expect(result.needsIntervention).toBe(true);
      expect(result.recommendations.length).toBeGreaterThan(0);
    });

    it("TC-HEA-008: should detect stunted growth when HAZ < -2", () => {
      const result = evaluateGrowthStatus({
        ageMonths: 36,
        gender: "male",
        heightCm: 84, // Very short for 36 months
        weightKg: 11,
        haz: -2.5,
        whz: -2.1,
      });
      expect(result.status).toBe("THAP_COI");
      expect(result.needsIntervention).toBe(true);
    });

    it("TC-HEA-009: should detect underweight when WAZ < -2 without severe stunting", () => {
      const result = evaluateGrowthStatus({
        ageMonths: 36,
        gender: "female",
        heightCm: 95,
        weightKg: 10.5,
        haz: 0.1,
        waz: -2.3,
      });
      expect(result.status).toBe("NHE_CAN");
      expect(result.needsIntervention).toBe(true);
    });
  });
});
