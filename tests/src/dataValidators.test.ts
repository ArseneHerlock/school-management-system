import { describe, it, expect } from "vitest";
import {
  validateStudentInput,
  validateStaffInput,
  isValidVietnamesePhone,
  isValidEmail,
  containsSuspiciousInjection,
  StudentInput,
  StaffInput,
} from "./dataValidators";

describe("TC-VAL: Data Validation & Security Sanitization Suite", () => {
  describe("Vietnamese Phone Number Format Validation", () => {
    it("TC-VAL-001: should validate standard 10-digit Vietnamese carrier prefixes", () => {
      expect(isValidVietnamesePhone("0912345678")).toBe(true); // Viettel/Vina
      expect(isValidVietnamesePhone("0868123456")).toBe(true); // Viettel 086
      expect(isValidVietnamesePhone("0701234567")).toBe(true); // Mobi 070
      expect(isValidVietnamesePhone("0389999888")).toBe(true); // Viettel 038
      expect(isValidVietnamesePhone("0581234567")).toBe(true); // Vietnamobile 058
    });

    it("TC-VAL-002: should accept +84 country code format", () => {
      expect(isValidVietnamesePhone("+84988776655")).toBe(true);
      expect(isValidVietnamesePhone("+84 988 776 655")).toBe(true);
      expect(isValidVietnamesePhone("0988-776-655")).toBe(true);
    });

    it("TC-VAL-003: should reject invalid phone numbers", () => {
      expect(isValidVietnamesePhone("")).toBe(false);
      expect(isValidVietnamesePhone("123456789")).toBe(false); // Too short
      expect(isValidVietnamesePhone("091234567890")).toBe(false); // Too long
      expect(isValidVietnamesePhone("0123456789")).toBe(false); // Deprecated 11-digit prefix 012
      expect(isValidVietnamesePhone("abcdefghij")).toBe(false);
      expect(isValidVietnamesePhone(undefined)).toBe(false);
    });
  });

  describe("Email Format Validation", () => {
    it("TC-VAL-004: should validate proper email addresses", () => {
      expect(isValidEmail("admin@mamnon.edu.vn")).toBe(true);
      expect(isValidEmail("teacher.an@school.com")).toBe(true);
      expect(isValidEmail("user+test@sub.domain.org")).toBe(true);
    });

    it("TC-VAL-005: should reject malformed emails", () => {
      expect(isValidEmail("plainaddress")).toBe(false);
      expect(isValidEmail("@missingusername.com")).toBe(false);
      expect(isValidEmail("missingdomain@")).toBe(false);
      expect(isValidEmail("two@@at.com")).toBe(false);
      expect(isValidEmail("")).toBe(false);
      expect(isValidEmail(undefined)).toBe(false);
    });
  });

  describe("Security Injection Detection (XSS & SQLi)", () => {
    it("TC-VAL-006: should flag dangerous script injection payloads", () => {
      expect(containsSuspiciousInjection("<script>alert('pwned')</script>")).toBe(true);
      expect(containsSuspiciousInjection("<img src=x onerror=alert(1)>")).toBe(true);
      expect(containsSuspiciousInjection("javascript:void(0)")).toBe(true);
    });

    it("TC-VAL-007: should flag SQL injection patterns", () => {
      expect(containsSuspiciousInjection("admin' --")).toBe(true);
      expect(containsSuspiciousInjection("test';drop table students;")).toBe(true);
      expect(containsSuspiciousInjection("1 union select null, username, password")).toBe(true);
    });

    it("TC-VAL-008: should allow benign normal text with Vietnamese diacritics", () => {
      expect(containsSuspiciousInjection("Trần Thị Ngọc Diệp")).toBe(false);
      expect(containsSuspiciousInjection("Lớp Chồi 1 - Năm học 2026-2027")).toBe(false);
    });
  });

  describe("Student Profile Input Validation", () => {
    it("TC-VAL-009: should pass valid student data", () => {
      const student: StudentInput = {
        fullName: "Nguyễn Hoàng Nam",
        dateOfBirth: "2023-05-15", // ~3.5 years old
        gender: "Nam",
        emergencyContactPhone: "0987654321",
      };
      const result = validateStudentInput(student);
      expect(result.isValid).toBe(true);
      expect(Object.keys(result.errors)).toHaveLength(0);
    });

    it("TC-VAL-010: should reject student with date of birth in future", () => {
      const student: StudentInput = {
        fullName: "Bé Tương Lai",
        dateOfBirth: "2030-01-01",
        gender: "Nam",
      };
      const result = validateStudentInput(student);
      expect(result.isValid).toBe(false);
      expect(result.errors.dateOfBirth).toBe("Ngày sinh không thể ở tương lai");
    });

    it("TC-VAL-011: should reject student exceeding preschool age limit (> 12 years old)", () => {
      const student: StudentInput = {
        fullName: "Học sinh quá tuổi",
        dateOfBirth: "2000-01-01",
        gender: "Nữ",
      };
      const result = validateStudentInput(student);
      expect(result.isValid).toBe(false);
      expect(result.errors.dateOfBirth).toContain("Độ tuổi mầm non/tiểu học không hợp lệ");
    });

    it("TC-VAL-012: should reject student name containing XSS injection", () => {
      const student: Partial<StudentInput> = {
        fullName: "Bé <script>alert(1)</script>",
        dateOfBirth: "2023-01-01",
        gender: "Nam",
      };
      const result = validateStudentInput(student);
      expect(result.isValid).toBe(false);
      expect(result.errors.fullName).toBe("Họ và tên chứa ký tự không an toàn");
    });

    it("TC-VAL-013: should reject invalid gender", () => {
      const student: Partial<StudentInput> = {
        fullName: "Bé An",
        dateOfBirth: "2023-01-01",
        gender: "Khác", // Must be "Nam" or "Nữ"
      };
      const result = validateStudentInput(student);
      expect(result.isValid).toBe(false);
      expect(result.errors.gender).toBe("Giới tính phải là 'Nam' hoặc 'Nữ'");
    });
  });

  describe("Staff Profile Input Validation", () => {
    it("TC-VAL-014: should pass valid staff input", () => {
      const staff: StaffInput = {
        fullName: "Cô Lê Thị Thu",
        email: "thule@school.edu.vn",
        phoneNumber: "0903123456",
        role: "Teacher",
      };
      const result = validateStaffInput(staff);
      expect(result.isValid).toBe(true);
      expect(Object.keys(result.errors)).toHaveLength(0);
    });

    it("TC-VAL-015: should reject invalid staff role or phone", () => {
      const staff: StaffInput = {
        fullName: "Nguyễn Văn X",
        email: "test@domain.com",
        phoneNumber: "123", // Invalid phone
        role: "SuperHacker" as any, // Invalid role
      };
      const result = validateStaffInput(staff);
      expect(result.isValid).toBe(false);
      expect(result.errors.phoneNumber).toBeDefined();
      expect(result.errors.role).toBeDefined();
    });
  });
});
