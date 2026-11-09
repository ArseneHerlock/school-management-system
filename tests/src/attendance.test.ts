import { describe, it, expect } from "vitest";
import {
  calculateAttendanceSummary,
  validateAttendanceRecord,
  AttendanceRecord,
} from "./attendance";

describe("TC-ATT: Attendance Tracking & Calculations Suite", () => {
  describe("Attendance Summary Calculations", () => {
    it("TC-ATT-001: should return zero metrics when attendance list is empty", () => {
      const summary = calculateAttendanceSummary([]);
      expect(summary).toEqual({
        total: 0,
        present: 0,
        absentWithPermission: 0,
        absentWithoutPermission: 0,
        late: 0,
        attendanceRate: 0,
      });
    });

    it("TC-ATT-002: should correctly calculate 100% attendance rate when all students are present", () => {
      const records: AttendanceRecord[] = [
        { hocSinhId: "HS-01", ngay: "2026-11-05", trangThai: "Có mặt" },
        { hocSinhId: "HS-02", ngay: "2026-11-05", trangThai: "Có mặt" },
        { hocSinhId: "HS-03", ngay: "2026-11-05", trangThai: "Có mặt" },
      ];
      const summary = calculateAttendanceSummary(records);
      expect(summary.total).toBe(3);
      expect(summary.present).toBe(3);
      expect(summary.absentWithPermission).toBe(0);
      expect(summary.absentWithoutPermission).toBe(0);
      expect(summary.attendanceRate).toBe(100);
    });

    it("TC-ATT-003: should calculate mixed statuses accurately including late arrival", () => {
      const records: AttendanceRecord[] = [
        { hocSinhId: "HS-01", ngay: "2026-11-05", trangThai: "Có mặt" },
        { hocSinhId: "HS-02", ngay: "2026-11-05", trangThai: "Đi muộn" },
        { hocSinhId: "HS-03", ngay: "2026-11-05", trangThai: "Vắng có phép" },
        { hocSinhId: "HS-04", ngay: "2026-11-05", trangThai: "Vắng không phép" },
      ];
      const summary = calculateAttendanceSummary(records);
      expect(summary.total).toBe(4);
      expect(summary.present).toBe(2); // 1 on-time + 1 late
      expect(summary.late).toBe(1);
      expect(summary.absentWithPermission).toBe(1);
      expect(summary.absentWithoutPermission).toBe(1);
      expect(summary.attendanceRate).toBe(50); // 2 out of 4 = 50%
    });

    it("TC-ATT-004: should handle case-insensitive and unaccented status aliases", () => {
      const records: AttendanceRecord[] = [
        { hocSinhId: "HS-01", ngay: "2026-11-05", trangThai: "CO MAT" },
        { hocSinhId: "HS-02", ngay: "2026-11-05", trangThai: "vang co phep" },
        { hocSinhId: "HS-03", ngay: "2026-11-05", trangThai: "di muon" },
      ];
      const summary = calculateAttendanceSummary(records);
      expect(summary.present).toBe(2);
      expect(summary.late).toBe(1);
      expect(summary.absentWithPermission).toBe(1);
    });
  });

  describe("Attendance Record Validation", () => {
    it("TC-ATT-005: should pass validation for a valid attendance record", () => {
      const valid: AttendanceRecord = {
        hocSinhId: "HS-12345",
        ngay: "2026-11-05",
        trangThai: "Có mặt",
        gioDen: "07:30",
        gioVe: "16:45",
      };
      const result = validateAttendanceRecord(valid);
      expect(result.isValid).toBe(true);
      expect(result.errors).toHaveLength(0);
    });

    it("TC-ATT-006: should reject record missing student ID", () => {
      const invalid = {
        hocSinhId: "",
        ngay: "2026-11-05",
        trangThai: "Có mặt",
      };
      const result = validateAttendanceRecord(invalid);
      expect(result.isValid).toBe(false);
      expect(result.errors).toContain("Mã học sinh không được để trống");
    });

    it("TC-ATT-007: should reject malformed date format", () => {
      const invalid = {
        hocSinhId: "HS-01",
        ngay: "05/11/2026", // Wrong format (expected YYYY-MM-DD)
        trangThai: "Có mặt",
      };
      const result = validateAttendanceRecord(invalid);
      expect(result.isValid).toBe(false);
      expect(result.errors).toContain("Ngày điểm danh không hợp lệ (định dạng chuẩn YYYY-MM-DD)");
    });

    it("TC-ATT-008: should reject arrival time after departure time", () => {
      const invalid: AttendanceRecord = {
        hocSinhId: "HS-01",
        ngay: "2026-11-05",
        trangThai: "Có mặt",
        gioDen: "17:00",
        gioVe: "07:30", // Departure before arrival
      };
      const result = validateAttendanceRecord(invalid);
      expect(result.isValid).toBe(false);
      expect(result.errors).toContain("Giờ đến không thể sau giờ về");
    });

    it("TC-ATT-009: should reject unsupported status value", () => {
      const invalid = {
        hocSinhId: "HS-01",
        ngay: "2026-11-05",
        trangThai: "Trạng thái tự chế",
      };
      const result = validateAttendanceRecord(invalid);
      expect(result.isValid).toBe(false);
      expect(result.errors).toContain("Trạng thái điểm danh không hợp lệ");
    });
  });
});
