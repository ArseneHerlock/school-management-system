import { CurrentUser } from "./types";

export const TOKEN_KEY = "school_access_token";
export const PWD_KEY = "school_password_change_token";

/**
 * Lấy Access Token đang lưu trong trình duyệt
 */
export function getAccessToken(): string | null {
  if (typeof window === "undefined" || !window.localStorage) {
    return null;
  }
  return localStorage.getItem(TOKEN_KEY);
}

/**
 * Lưu hoặc xóa Access Token trong trình duyệt
 */
export function setAccessToken(tokenValue: string | null): void {
  if (typeof window === "undefined" || !window.localStorage) {
    return;
  }
  if (tokenValue) {
    localStorage.setItem(TOKEN_KEY, tokenValue);
  } else {
    localStorage.removeItem(TOKEN_KEY);
  }
}

/**
 * Lấy Token đổi mật khẩu lần đầu (nếu có)
 */
export function getPasswordChangeToken(): string | null {
  if (typeof window === "undefined" || !window.localStorage) {
    return null;
  }
  return localStorage.getItem(PWD_KEY);
}

/**
 * Lưu hoặc xóa Token đổi mật khẩu lần đầu
 */
export function setPasswordChangeToken(tokenValue: string | null): void {
  if (typeof window === "undefined" || !window.localStorage) {
    return;
  }
  if (tokenValue) {
    localStorage.setItem(PWD_KEY, tokenValue);
  } else {
    localStorage.removeItem(PWD_KEY);
  }
}

/**
 * Đăng xuất: Xóa sạch toàn bộ token phiên làm việc và chuyển về trang đăng nhập
 */
export function logout(): void {
  setAccessToken(null);
  setPasswordChangeToken(null);
  if (typeof window !== "undefined") {
    try {
      if (window.localStorage) {
        localStorage.removeItem("school_user");
        localStorage.removeItem("school_current_user");
        localStorage.removeItem("school_access_token");
        localStorage.removeItem("school_password_change_token");
      }
      if (window.sessionStorage) {
        sessionStorage.clear();
      }
    } catch {}
    if (window.location) {
      window.location.href = "/login";
    }
  }
}

/**
 * Giải mã phần thông tin (payload) của chuỗi JWT token
 */
export function decodeJwtPayload(jwtToken: string): Record<string, any> | null {
  if (!jwtToken || typeof jwtToken !== "string") {
    return null;
  }
  try {
    const tokenParts = jwtToken.split(".");
    if (tokenParts.length < 2) {
      return null;
    }

    const payloadBase64Url = tokenParts[1];
    if (!payloadBase64Url) return null;

    const normalizedBase64 = payloadBase64Url
      .replace(/-/g, "+")
      .replace(/_/g, "/");

    // Add padding if needed
    const padLen = (4 - (normalizedBase64.length % 4)) % 4;
    const padded = normalizedBase64 + "=".repeat(padLen);

    const binaryString = atob(padded);
    const bytes = Uint8Array.from(binaryString, (c) => c.charCodeAt(0));
    const decodedString = new TextDecoder().decode(bytes);

    return JSON.parse(decodedString);
  } catch (error) {
    return null;
  }
}

/**
 * Kiểm tra xem JWT Token đã hết hạn chưa (dựa trên claim exp)
 */
export function isTokenExpired(jwtToken: string, clockSkewSeconds = 0): boolean {
  const payload = decodeJwtPayload(jwtToken);
  if (!payload || typeof payload.exp !== "number") {
    return true;
  }
  const now = Math.floor(Date.now() / 1000);
  return payload.exp <= now + clockSkewSeconds;
}

/**
 * Lấy thông tin tài khoản đang đăng nhập từ token hiện tại
 */
export function currentUser(): CurrentUser | null {
  const activeToken = getAccessToken() || getPasswordChangeToken();
  if (!activeToken) {
    return null;
  }

  const payload = decodeJwtPayload(activeToken);
  if (!payload) {
    return null;
  }

  let rolesList: string[] = [];
  const rawRole =
    payload["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] ||
    payload.role ||
    payload.roles;

  if (Array.isArray(rawRole)) {
    rolesList = rawRole.map((r) => String(r).trim()).filter(Boolean);
  } else if (rawRole) {
    rolesList = [String(rawRole).trim()];
  }

  const rawUserId =
    payload.sub ||
    payload.nameid ||
    payload[
      "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"
    ] ||
    payload.id ||
    payload.userId ||
    payload.UserId ||
    "";

  const fullName =
    payload["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name"] ||
    payload.name ||
    payload.unique_name ||
    payload.fullName ||
    payload.FullName ||
    "";

  const username = payload.name || payload.unique_name || "";

  return {
    id: String(rawUserId).toLowerCase().trim(),
    name: String(fullName).trim(),
    username: String(username).trim(),
    roles: rolesList,
  };
}
