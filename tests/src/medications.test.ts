import { describe, it, expect } from "vitest";
import {
  canTransitionMedicationStatus,
  triageSpecialCondition,
  SpecialConditionItem,
} from "./medications";

describe("TC-MED: Medications & Special Health Conditions Suite", () => {
  describe("Medication Status Transition State Machine", () => {
    it("TC-MED-001: should allow transition from CHO_TIEP_NHAN to DA_TIEP_NHAN", () => {
      const result = canTransitionMedicationStatus("CHO_TIEP_NHAN", "DA_TIEP_NHAN");
      expect(result.allowed).toBe(true);
    });

    it("TC-MED-002: should allow transition from DA_TIEP_NHAN to DA_CHO_UONG", () => {
      const result = canTransitionMedicationStatus("DA_TIEP_NHAN", "DA_CHO_UONG");
      expect(result.allowed).toBe(true);
    });

    it("TC-MED-003: should allow transition to SU_CO from CHO_TIEP_NHAN or DA_TIEP_NHAN", () => {
      expect(canTransitionMedicationStatus("CHO_TIEP_NHAN", "SU_CO").allowed).toBe(true);
      expect(canTransitionMedicationStatus("DA_TIEP_NHAN", "SU_CO").allowed).toBe(true);
    });

    it("TC-MED-004: should reject forbidden transition from CHO_TIEP_NHAN directly to DA_CHO_UONG", () => {
      const result = canTransitionMedicationStatus("CHO_TIEP_NHAN", "DA_CHO_UONG");
      expect(result.allowed).toBe(false);
      expect(result.reason).toContain("Không thể chuyển trạng thái");
    });

    it("TC-MED-005: should reject transition once medication has been given (DA_CHO_UONG is terminal)", () => {
      expect(canTransitionMedicationStatus("DA_CHO_UONG", "CHO_TIEP_NHAN").allowed).toBe(false);
      expect(canTransitionMedicationStatus("DA_CHO_UONG", "DA_TIEP_NHAN").allowed).toBe(false);
    });

    it("TC-MED-006: should allow recovery transition from SU_CO to DA_TIEP_NHAN", () => {
      const result = canTransitionMedicationStatus("SU_CO", "DA_TIEP_NHAN");
      expect(result.allowed).toBe(true);
    });

    it("TC-MED-007: should allow same status without error", () => {
      expect(canTransitionMedicationStatus("DA_TIEP_NHAN", "DA_TIEP_NHAN").allowed).toBe(true);
    });
  });

  describe("Special Health Condition Triage & Emergency Assessment", () => {
    it("TC-MED-008: should triage critical severity 3 as RED alert", () => {
      const condition: SpecialConditionItem = {
        id: "C-1",
        hocSinhId: "HS-01",
        loaiBenh: "DI_UNG",
        tenBenh: "Dị ứng đậu phộng sốc phản vệ",
        mucDoNguyHiem: 3,
      };
      const triage = triageSpecialCondition(condition);
      expect(triage.isCritical).toBe(true);
      expect(triage.priorityScore).toBe(10);
      expect(triage.alertColor).toBe("red");
    });

    it("TC-MED-009: should escalate heart and seizure conditions with level 2 to critical RED", () => {
      const heartCondition: SpecialConditionItem = {
        id: "C-2",
        hocSinhId: "HS-02",
        loaiBenh: "TIM_MACH",
        tenBenh: "Tim bẩm sinh thông liên thất",
        mucDoNguyHiem: 2,
      };
      const triage = triageSpecialCondition(heartCondition);
      expect(triage.isCritical).toBe(true);
      expect(triage.alertColor).toBe("red");
    });

    it("TC-MED-010: should triage level 2 non-critical conditions as ORANGE alert", () => {
      const condition: SpecialConditionItem = {
        id: "C-3",
        hocSinhId: "HS-03",
        loaiBenh: "DI_UNG",
        tenBenh: "Dị ứng thời tiết nổi mẩn",
        mucDoNguyHiem: 2,
      };
      const triage = triageSpecialCondition(condition);
      expect(triage.isCritical).toBe(false);
      expect(triage.priorityScore).toBe(5);
      expect(triage.alertColor).toBe("orange");
    });

    it("TC-MED-011: should triage mild condition (level 1) as YELLOW alert", () => {
      const condition: SpecialConditionItem = {
        id: "C-4",
        hocSinhId: "HS-04",
        loaiBenh: "KHAC",
        tenBenh: "Viêm mũi dị ứng nhẹ",
        mucDoNguyHiem: 1,
      };
      const triage = triageSpecialCondition(condition);
      expect(triage.isCritical).toBe(false);
      expect(triage.priorityScore).toBe(1);
      expect(triage.alertColor).toBe("yellow");
    });
  });
});
