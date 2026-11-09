import { describe, it, expect, beforeEach, vi, afterEach } from "vitest";
import {
  api,
  request,
  normalizeList,
  getFullApiUrl,
  getApiBaseUrl,
  buildProxyUrl,
  setAccessToken,
} from "./client";

describe("TC-API: HTTP API Client & Proxy Suite", () => {
  beforeEach(() => {
    localStorage.clear();
    vi.restoreAllMocks();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  describe("URL Builders & Base URL Detection", () => {
    it("TC-API-001: should return empty string or localhost base url based on environment", () => {
      const base = getApiBaseUrl();
      expect(typeof base).toBe("string");
    });

    it("TC-API-002: should format full API URL with external absolute URLs untouched", () => {
      expect(getFullApiUrl("https://storage.googleapis.com/images/avatar.png")).toBe(
        "https://storage.googleapis.com/images/avatar.png"
      );
      expect(getFullApiUrl("http://localhost:5000/api")).toBe("http://localhost:5000/api");
      expect(getFullApiUrl("data:image/png;base64,123")).toBe("data:image/png;base64,123");
      expect(getFullApiUrl("blob:http://localhost/uuid")).toBe("blob:http://localhost/uuid");
      expect(getFullApiUrl("")).toBe("");
      expect(getFullApiUrl(null)).toBe("");
      expect(getFullApiUrl(undefined)).toBe("");
    });

    it("TC-API-003: should build correct proxy URL with leading slash normalization", () => {
      const url1 = buildProxyUrl("attendance", "/api/DiemDanh");
      expect(url1).toContain("/api/backend/attendance/api/DiemDanh");

      const url2 = buildProxyUrl("billing", "fees");
      expect(url2).toContain("/api/backend/billing/fees");
    });
  });

  describe("Normalize List Utility", () => {
    it("TC-API-004: should return identical array when input is already an array", () => {
      const array = [{ id: 1 }, { id: 2 }];
      expect(normalizeList(array)).toBe(array);
    });

    it("TC-API-005: should extract array from all known pagination envelope structures", () => {
      expect(normalizeList({ items: [1, 2] })).toEqual([1, 2]);
      expect(normalizeList({ Items: [3, 4] })).toEqual([3, 4]);
      expect(normalizeList({ data: [5, 6] })).toEqual([5, 6]);
      expect(normalizeList({ Data: [7, 8] })).toEqual([7, 8]);
      expect(normalizeList({ results: [9, 10] })).toEqual([9, 10]);
      expect(normalizeList({ Results: [11, 12] })).toEqual([11, 12]);
    });

    it("TC-API-006: should return empty array for null, undefined, primitives, or non-array envelopes", () => {
      expect(normalizeList(null)).toEqual([]);
      expect(normalizeList(undefined)).toEqual([]);
      expect(normalizeList("string value")).toEqual([]);
      expect(normalizeList(12345)).toEqual([]);
      expect(normalizeList(true)).toEqual([]);
      expect(normalizeList({})).toEqual([]);
      expect(normalizeList({ data: "not an array" })).toEqual([]);
    });
  });

  describe("HTTP Request Operations & Headers", () => {
    it("TC-API-007: should inject Authorization Bearer header when token is stored", async () => {
      setAccessToken("mock-bearer-token");

      let capturedHeaders: Headers | null = null;
      vi.stubGlobal(
        "fetch",
        vi.fn().mockImplementation((url, options) => {
          capturedHeaders = options.headers;
          return Promise.resolve({
            ok: true,
            status: 200,
            text: () => Promise.resolve(JSON.stringify({ success: true })),
          });
        })
      );

      const res = await api.get("auth", "/profile");
      expect(res).toEqual({ success: true });
      expect(capturedHeaders?.get("Authorization")).toBe("Bearer mock-bearer-token");
    });

    it("TC-API-008: should serialize JSON body and set Content-Type header on POST", async () => {
      let capturedBody: any = null;
      let capturedContentType: string | null = null;

      vi.stubGlobal(
        "fetch",
        vi.fn().mockImplementation((url, options) => {
          capturedBody = options.body;
          capturedContentType = options.headers.get("Content-Type");
          return Promise.resolve({
            ok: true,
            status: 201,
            text: () => Promise.resolve(JSON.stringify({ id: "NEW-123" })),
          });
        })
      );

      const payload = { title: "Thông báo mới", content: "Nội dung" };
      const res = await api.post("news", "/api/news", payload);

      expect(res).toEqual({ id: "NEW-123" });
      expect(capturedContentType).toBe("application/json");
      expect(capturedBody).toBe(JSON.stringify(payload));
    });

    it("TC-API-009: should support PUT, PATCH, and DELETE verbs", async () => {
      const mockFetch = vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        text: () => Promise.resolve(JSON.stringify({ ok: true })),
      });
      vi.stubGlobal("fetch", mockFetch);

      await api.put("classes", "/1", { name: "Lớp Chồi 1" });
      expect(mockFetch).toHaveBeenLastCalledWith(
        expect.stringContaining("/api/backend/classes/1"),
        expect.objectContaining({ method: "PUT" })
      );

      await api.patch("classes", "/1/status", { active: true });
      expect(mockFetch).toHaveBeenLastCalledWith(
        expect.stringContaining("/api/backend/classes/1/status"),
        expect.objectContaining({ method: "PATCH" })
      );

      await api.delete("classes", "/1");
      expect(mockFetch).toHaveBeenLastCalledWith(
        expect.stringContaining("/api/backend/classes/1"),
        expect.objectContaining({ method: "DELETE" })
      );
    });
  });

  describe("Error Handling & HTTP Status Scenarios", () => {
    it("TC-API-010: should throw meaningful error with server response message on 400 Bad Request", async () => {
      vi.stubGlobal(
        "fetch",
        vi.fn().mockResolvedValue({
          ok: false,
          status: 400,
          text: () => Promise.resolve(JSON.stringify({ message: "Dữ liệu ngày sinh không hợp lệ" })),
        })
      );

      await expect(api.post("students", "/create", {})).rejects.toThrow(
        "Dữ liệu ngày sinh không hợp lệ"
      );
    });

    it("TC-API-011: should fallback to title or HTTP status when message is absent", async () => {
      vi.stubGlobal(
        "fetch",
        vi.fn().mockResolvedValue({
          ok: false,
          status: 404,
          text: () => Promise.resolve(JSON.stringify({ title: "Không tìm thấy hồ sơ học sinh" })),
        })
      );

      await expect(api.get("students", "/not-found-id")).rejects.toThrow(
        "Không tìm thấy hồ sơ học sinh"
      );
    });

    it("TC-API-012: should trigger logout and redirect on 401 Unauthorized", async () => {
      setAccessToken("expired-token");

      const originalLocation = window.location;
      delete (window as any).location;
      window.location = { pathname: "/dashboard", href: "" } as any;

      vi.stubGlobal(
        "fetch",
        vi.fn().mockResolvedValue({
          ok: false,
          status: 401,
          text: () => Promise.resolve("Phiên đăng nhập đã hết hạn"),
        })
      );

      await expect(api.get("auth", "/me")).rejects.toThrow();
      expect(localStorage.getItem("school_access_token")).toBeNull();
      expect(window.location.href).toBe("/login");

      window.location = originalLocation;
    });

    it("TC-API-013: should handle raw text / non-JSON error response on 500 Server Error", async () => {
      vi.stubGlobal(
        "fetch",
        vi.fn().mockResolvedValue({
          ok: false,
          status: 500,
          text: () => Promise.resolve("Internal Database Connection Timeout"),
        })
      );

      await expect(api.get("billing", "/fees")).rejects.toThrow(
        "Internal Database Connection Timeout"
      );
    });

    it("TC-API-014: should catch network failure (fetch rejected) and wrap in informative Error", async () => {
      vi.stubGlobal(
        "fetch",
        vi.fn().mockRejectedValue(new TypeError("Failed to fetch"))
      );

      await expect(api.get("health", "/records")).rejects.toThrow(
        "Lỗi kết nối mạng: Failed to fetch"
      );
    });
  });
});
