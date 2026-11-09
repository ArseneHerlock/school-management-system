import { describe, it, expect, beforeEach, vi, afterEach } from "vitest";
import {
  getAccessToken,
  setAccessToken,
  getPasswordChangeToken,
  setPasswordChangeToken,
  logout,
  decodeJwtPayload,
  isTokenExpired,
  currentUser,
  TOKEN_KEY,
  PWD_KEY,
} from "./authStorage";

// Helper to create mock JWT tokens
function createTestJwt(payload: Record<string, any>): string {
  const header = btoa(JSON.stringify({ alg: "HS256", typ: "JWT" }));
  const jsonStr = JSON.stringify(payload);
  const bytes = new TextEncoder().encode(jsonStr);
  let binary = "";
  bytes.forEach((b) => (binary += String.fromCharCode(b)));
  const base64UrlPayload = btoa(binary)
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/, "");
  return `${header}.${base64UrlPayload}.mocksignature`;
}

describe("TC-AUTH: Authentication & Token Storage Suite", () => {
  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    vi.restoreAllMocks();
  });

  describe("Token Storage Operations (Local Storage)", () => {
    it("TC-AUTH-001: should return null when access token does not exist", () => {
      expect(getAccessToken()).toBeNull();
    });

    it("TC-AUTH-002: should save and retrieve access token correctly", () => {
      setAccessToken("test-token-12345");
      expect(getAccessToken()).toBe("test-token-12345");
      expect(localStorage.getItem(TOKEN_KEY)).toBe("test-token-12345");
    });

    it("TC-AUTH-003: should remove token when setAccessToken is passed null or empty", () => {
      setAccessToken("valid-token");
      expect(getAccessToken()).toBe("valid-token");
      setAccessToken(null);
      expect(getAccessToken()).toBeNull();
      expect(localStorage.getItem(TOKEN_KEY)).toBeNull();
    });

    it("TC-AUTH-004: should set and get password change token", () => {
      setPasswordChangeToken("pwd-change-token");
      expect(getPasswordChangeToken()).toBe("pwd-change-token");
      expect(localStorage.getItem(PWD_KEY)).toBe("pwd-change-token");
      setPasswordChangeToken(null);
      expect(getPasswordChangeToken()).toBeNull();
    });
  });

  describe("JWT Decoding & Parsing", () => {
    it("TC-AUTH-005: should decode valid JWT payload with standard claims", () => {
      const payload = {
        sub: "user-123",
        name: "Nguyễn Văn A",
        role: "Teacher",
        exp: 1893456000,
      };
      const token = createTestJwt(payload);
      const decoded = decodeJwtPayload(token);
      expect(decoded).not.toBeNull();
      expect(decoded?.sub).toBe("user-123");
      expect(decoded?.name).toBe("Nguyễn Văn A");
      expect(decoded?.role).toBe("Teacher");
    });

    it("TC-AUTH-006: should decode UTF-8 characters and Vietnamese accents correctly", () => {
      const payload = {
        name: "Trần Thị Ánh Tuyết",
        school: "Trường Mầm Non Hướng Dương",
      };
      const token = createTestJwt(payload);
      const decoded = decodeJwtPayload(token);
      expect(decoded?.name).toBe("Trần Thị Ánh Tuyết");
      expect(decoded?.school).toBe("Trường Mầm Non Hướng Dương");
    });

    it("TC-AUTH-007: should return null for malformed or non-JWT strings", () => {
      expect(decodeJwtPayload("")).toBeNull();
      expect(decodeJwtPayload("not-a-jwt")).toBeNull();
      expect(decodeJwtPayload("header-only")).toBeNull();
      expect(decodeJwtPayload("invalid.base64!@#.signature")).toBeNull();
      expect(decodeJwtPayload(null as any)).toBeNull();
      expect(decodeJwtPayload(undefined as any)).toBeNull();
    });
  });

  describe("Token Expiration Check", () => {
    it("TC-AUTH-008: should identify an active (non-expired) token", () => {
      const futureExp = Math.floor(Date.now() / 1000) + 3600; // 1 hour later
      const token = createTestJwt({ sub: "1", exp: futureExp });
      expect(isTokenExpired(token)).toBe(false);
    });

    it("TC-AUTH-009: should identify an expired token", () => {
      const pastExp = Math.floor(Date.now() / 1000) - 60; // 1 min ago
      const token = createTestJwt({ sub: "1", exp: pastExp });
      expect(isTokenExpired(token)).toBe(true);
    });

    it("TC-AUTH-010: should return expired for token without exp claim or invalid token", () => {
      const noExpToken = createTestJwt({ sub: "1" });
      expect(isTokenExpired(noExpToken)).toBe(true);
      expect(isTokenExpired("invalid-token")).toBe(true);
    });

    it("TC-AUTH-011: should handle clock skew parameter", () => {
      const now = Math.floor(Date.now() / 1000);
      const token = createTestJwt({ sub: "1", exp: now + 30 }); // expires in 30s
      expect(isTokenExpired(token, 0)).toBe(false);
      // If clock skew is 60s, it considers it expired already
      expect(isTokenExpired(token, 60)).toBe(true);
    });
  });

  describe("Current User Claim Mapping", () => {
    it("TC-AUTH-012: should return null when no token is present", () => {
      expect(currentUser()).toBeNull();
    });

    it("TC-AUTH-013: should map Microsoft WCF / standard claims to unified CurrentUser object", () => {
      const msClaimsToken = createTestJwt({
        "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier": "UUID-ABC-123",
        "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name": "Lê Văn B",
        "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "Admin",
      });
      setAccessToken(msClaimsToken);

      const user = currentUser();
      expect(user).not.toBeNull();
      expect(user?.id).toBe("uuid-abc-123");
      expect(user?.name).toBe("Lê Văn B");
      expect(user?.roles).toEqual(["Admin"]);
    });

    it("TC-AUTH-014: should handle array of multiple roles correctly", () => {
      const multiRoleToken = createTestJwt({
        id: "USR-001",
        name: "Hoàng Quản Trị",
        roles: ["Teacher", "Accountant"],
      });
      setAccessToken(multiRoleToken);

      const user = currentUser();
      expect(user?.roles).toEqual(["Teacher", "Accountant"]);
    });

    it("TC-AUTH-015: should fallback to password change token if access token is absent", () => {
      const pwdToken = createTestJwt({
        userId: "FIRST-LOGIN-USER",
        name: "Người dùng mới",
        role: "Teacher",
      });
      setPasswordChangeToken(pwdToken);

      const user = currentUser();
      expect(user?.id).toBe("first-login-user");
      expect(user?.name).toBe("Người dùng mới");
    });
  });

  describe("Logout Workflow", () => {
    it("TC-AUTH-016: should purge all tokens, local storage and session storage on logout", () => {
      setAccessToken("token-to-delete");
      setPasswordChangeToken("pwd-to-delete");
      localStorage.setItem("school_user", JSON.stringify({ name: "test" }));
      sessionStorage.setItem("some_session_key", "active");

      // Mock window.location
      const originalLocation = window.location;
      delete (window as any).location;
      window.location = { href: "" } as any;

      logout();

      expect(getAccessToken()).toBeNull();
      expect(getPasswordChangeToken()).toBeNull();
      expect(localStorage.getItem("school_user")).toBeNull();
      expect(sessionStorage.getItem("some_session_key")).toBeNull();
      expect(window.location.href).toBe("/login");

      window.location = originalLocation;
    });
  });
});
