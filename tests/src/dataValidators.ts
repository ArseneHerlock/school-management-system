export interface StudentInput {
  fullName: string;
  dateOfBirth: string; // YYYY-MM-DD
  gender: "Nam" | "Nữ" | string;
  classId?: string;
  parentId?: string;
  emergencyContactPhone?: string;
  address?: string;
}

export interface StaffInput {
  fullName: string;
  email: string;
  phoneNumber: string;
  role: "Teacher" | "Admin" | "Accountant" | "Principal" | string;
  dateOfJoining?: string;
}

export interface ValidationResult {
  isValid: boolean;
  errors: Record<string, string>;
}

export function isValidVietnamesePhone(phone?: string): boolean {
  if (!phone) return false;
  const clean = phone.replace(/\s+/g, "").replace(/[-.]/g, "");
  // Matches 03x, 05x, 07x, 08x, 09x with 10 digits, or +84...
  return /^(?:\+84|0)(?:3[2-9]|5[689]|7[06-9]|8[1-9]|9[0-9])[0-9]{7}$/.test(clean);
}

export function isValidEmail(email?: string): boolean {
  if (!email) return false;
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim());
}

export function containsSuspiciousInjection(input?: string): boolean {
  if (!input) return false;
  const lower = input.toLowerCase();
  const dangerousPatterns = [
    "<script",
    "javascript:",
    "onerror=",
    "onload=",
    "--",
    ";drop table",
    ";delete from",
    " union select ",
  ];
  return dangerousPatterns.some((pattern) => lower.includes(pattern));
}

export function validateStudentInput(input: Partial<StudentInput>): ValidationResult {
  const errors: Record<string, string> = {};

  if (!input.fullName || input.fullName.trim().length < 2) {
    errors.fullName = "Họ và tên học sinh phải có ít nhất 2 ký tự";
  } else if (input.fullName.trim().length > 100) {
    errors.fullName = "Họ và tên không được vượt quá 100 ký tự";
  } else if (containsSuspiciousInjection(input.fullName)) {
    errors.fullName = "Họ và tên chứa ký tự không an toàn";
  }

  if (!input.dateOfBirth || !/^\d{4}-\d{2}-\d{2}$/.test(input.dateOfBirth)) {
    errors.dateOfBirth = "Ngày sinh không đúng định dạng YYYY-MM-DD";
  } else {
    const dob = new Date(input.dateOfBirth);
    const now = new Date();
    if (isNaN(dob.getTime())) {
      errors.dateOfBirth = "Ngày sinh không hợp lệ";
    } else if (dob > now) {
      errors.dateOfBirth = "Ngày sinh không thể ở tương lai";
    } else {
      const ageYears = (now.getTime() - dob.getTime()) / (1000 * 60 * 60 * 24 * 365.25);
      if (ageYears > 12) {
        errors.dateOfBirth = "Độ tuổi mầm non/tiểu học không hợp lệ (> 12 tuổi)";
      }
    }
  }

  if (!input.gender || !["Nam", "Nữ"].includes(input.gender.trim())) {
    errors.gender = "Giới tính phải là 'Nam' hoặc 'Nữ'";
  }

  if (input.emergencyContactPhone && !isValidVietnamesePhone(input.emergencyContactPhone)) {
    errors.emergencyContactPhone = "Số điện thoại liên hệ khẩn cấp không đúng định dạng";
  }

  return {
    isValid: Object.keys(errors).length === 0,
    errors,
  };
}

export function validateStaffInput(input: Partial<StaffInput>): ValidationResult {
  const errors: Record<string, string> = {};

  if (!input.fullName || input.fullName.trim().length < 2) {
    errors.fullName = "Họ tên nhân sự không được để trống";
  }

  if (!input.email || !isValidEmail(input.email)) {
    errors.email = "Email không đúng định dạng";
  }

  if (!input.phoneNumber || !isValidVietnamesePhone(input.phoneNumber)) {
    errors.phoneNumber = "Số điện thoại di động không hợp lệ";
  }

  const validRoles = ["Teacher", "Admin", "Accountant", "Principal"];
  if (!input.role || !validRoles.includes(input.role)) {
    errors.role = "Vai trò nhân sự không hợp lệ";
  }

  return {
    isValid: Object.keys(errors).length === 0,
    errors,
  };
}
