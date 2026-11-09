import { describe, it, expect } from "vitest";
import {
  parseMomentDescription,
  buildMomentDescription,
  toIsoDateString,
  extractMonthKey,
  formatMonthLabel,
} from "./moments";

describe("TC-MOM: Moments & Activity Tagging Suite", () => {
  describe("Parse Moment Metadata Tags", () => {
    it("TC-MOM-001: should parse all structured metadata tags from description", () => {
      const desc =
        "[CLASS:C1:Lớp Chồi 1] [CHILD:HS1:Bé Minh Anh] [ACT:A1:Tập vẽ hoa mai] [CAT:Sáng tạo nghệ thuật] [DATE:2026-11-05] Hôm nay bé hoàn thành xuất sắc bức vẽ.";

      const parsed = parseMomentDescription(desc);
      expect(parsed.classId).toBe("C1");
      expect(parsed.className).toBe("Lớp Chồi 1");
      expect(parsed.childId).toBe("HS1");
      expect(parsed.childName).toBe("Bé Minh Anh");
      expect(parsed.activityId).toBe("A1");
      expect(parsed.activityTitle).toBe("Tập vẽ hoa mai");
      expect(parsed.category).toBe("Sáng tạo nghệ thuật");
      expect(parsed.date).toBe("2026-11-05");
      expect(parsed.cleanText).toBe("Hôm nay bé hoàn thành xuất sắc bức vẽ.");
      expect(parsed.scope).toBe("child");
    });

    it("TC-MOM-002: should detect class scope when no child tag is present", () => {
      const desc = "[CLASS:C1:Lớp Mầm 2] Các con đang vui chơi ngoài trời.";
      const parsed = parseMomentDescription(desc);
      expect(parsed.scope).toBe("class");
      expect(parsed.classId).toBe("C1");
      expect(parsed.cleanText).toBe("Các con đang vui chơi ngoài trời.");
    });

    it("TC-MOM-003: should fallback gracefully when description has no tags", () => {
      const desc = "Một ngày hoạt động vui vẻ của các bé.";
      const parsed = parseMomentDescription(desc);
      expect(parsed.scope).toBe("class");
      expect(parsed.cleanText).toBe("Một ngày hoạt động vui vẻ của các bé.");
      expect(parsed.category).toBe("Hoạt động học tập");
    });

    it("TC-MOM-004: should handle empty, null, or undefined descriptions defensively", () => {
      expect(parseMomentDescription("").cleanText).toBe("");
      expect(parseMomentDescription(undefined).cleanText).toBe("");
      expect(parseMomentDescription(null as any).cleanText).toBe("");
    });
  });

  describe("Build Moment Tagged String", () => {
    it("TC-MOM-005: should serialize tags and note into standard format", () => {
      const result = buildMomentDescription({
        classId: "C1",
        className: "Lớp Lá",
        childId: "HS2",
        childName: "Bé An",
        category: "Bữa ăn - Giấc ngủ",
        date: "2026-11-05",
        note: "Bé ăn ngoan hết suất cơm.",
      });

      expect(result).toContain("[CLASS:C1:Lớp Lá]");
      expect(result).toContain("[CHILD:HS2:Bé An]");
      expect(result).toContain("[CAT:Bữa ăn - Giấc ngủ]");
      expect(result).toContain("[DATE:2026-11-05]");
      expect(result).toContain("Bé ăn ngoan hết suất cơm.");
    });
  });

  describe("Date & Month Helpers", () => {
    it("TC-MOM-006: should convert Date object, ISO string, and valid date strings to YYYY-MM-DD", () => {
      expect(toIsoDateString(new Date("2026-11-05T08:00:00Z"))).toBe("2026-11-05");
      expect(toIsoDateString("2026-11-05T15:30:00+07:00")).toBe("2026-11-05");
      expect(toIsoDateString("2026-11-05")).toBe("2026-11-05");
      expect(toIsoDateString("")).toBe("");
      expect(toIsoDateString(null)).toBe("");
    });

    it("TC-MOM-007: should extract month key YYYY-MM from date input", () => {
      expect(extractMonthKey("2026-11-05")).toBe("2026-11");
      expect(extractMonthKey(new Date("2026-04-15T00:00:00Z"))).toBe("2026-04");
      expect(extractMonthKey("invalid-date")).toBe("");
    });

    it("TC-MOM-008: should format month key to readable label", () => {
      expect(formatMonthLabel("2026-11")).toBe("Tháng 11/2026");
      expect(formatMonthLabel("2025-01")).toBe("Tháng 01/2025");
      expect(formatMonthLabel("")).toBe("");
    });
  });
});
