import { describe, it, expect } from "vitest";
import { validateLeaveRequest, SubmitLeaveInput } from "./leave";

describe("TC-LEA: Leave Request Validation & Workflow Suite", () => {
  it("TC-LEA-001: should approve valid leave request for 1 day", () => {
    const input: SubmitLeaveInput = {
      childId: "HS-001",
      fromDate: "2026-11-05",
      toDate: "2026-11-05",
      reason: "Bé bị sốt nhẹ đi khám bác sĩ",
    };
    const result = validateLeaveRequest(input);
    expect(result.isValid).toBe(true);
    expect(result.errors).toHaveLength(0);
    expect(result.totalDays).toBe(1);
  });

  it("TC-LEA-002: should calculate multi-day leave correctly", () => {
    const input: SubmitLeaveInput = {
      childId: "HS-001",
      fromDate: "2026-11-05",
      toDate: "2026-11-07",
      reason: "Gia đình về quê ăn giỗ",
    };
    const result = validateLeaveRequest(input);
    expect(result.isValid).toBe(true);
    expect(result.totalDays).toBe(3); // 5, 6, 7 = 3 days
  });

  it("TC-LEA-003: should reject leave with inverted dates (from > to)", () => {
    const input: SubmitLeaveInput = {
      childId: "HS-001",
      fromDate: "2026-11-10",
      toDate: "2026-11-05",
      reason: "Đi du lịch cùng gia đình",
    };
    const result = validateLeaveRequest(input);
    expect(result.isValid).toBe(false);
    expect(result.errors).toContain("Ngày bắt đầu không thể sau ngày kết thúc");
  });

  it("TC-LEA-004: should reject leave request exceeding 30 continuous days", () => {
    const input: SubmitLeaveInput = {
      childId: "HS-001",
      fromDate: "2026-11-01",
      toDate: "2026-12-15", // 45 days
      reason: "Bé về quê nghỉ dài hạn cùng ông bà",
    };
    const result = validateLeaveRequest(input);
    expect(result.isValid).toBe(false);
    expect(result.errors).toContain("Thời gian xin nghỉ không được vượt quá 30 ngày liên tục");
  });

  it("TC-LEA-005: should reject missing or too short reason", () => {
    const input: SubmitLeaveInput = {
      childId: "HS-001",
      fromDate: "2026-11-05",
      toDate: "2026-11-05",
      reason: "Nghỉ", // Only 4 characters
    };
    const result = validateLeaveRequest(input);
    expect(result.isValid).toBe(false);
    expect(result.errors).toContain("Lý do xin nghỉ phải từ 5 ký tự trở lên");
  });

  it("TC-LEA-006: should reject empty student ID", () => {
    const input = {
      childId: "   ",
      fromDate: "2026-11-05",
      toDate: "2026-11-05",
      reason: "Lý do hợp lệ trên 5 ký tự",
    };
    const result = validateLeaveRequest(input);
    expect(result.isValid).toBe(false);
    expect(result.errors).toContain("Mã học sinh không được để trống");
  });
});
