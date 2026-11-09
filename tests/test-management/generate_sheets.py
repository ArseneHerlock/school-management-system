# -*- coding: utf-8 -*-
"""
Script tạo file bảng tính mẫu chuẩn doanh nghiệp tương thích 100% Google Sheets
Bao gồm: Dashboard, Ma trận Test Cases, Báo cáo lỗi (Defect Tracker), Hướng dẫn quy trình.
"""

import openpyxl
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter
import csv
import os

wb = openpyxl.Workbook()
# Remove default sheet
wb.remove(wb.active)

# Colors & Styles
FONT_TITLE = Font(name="Arial", size=14, bold=True, color="1F497D")
FONT_HEADER = Font(name="Arial", size=10, bold=True, color="FFFFFF")
FONT_BOLD = Font(name="Arial", size=10, bold=True)
FONT_REGULAR = Font(name="Arial", size=10)
FONT_PASS = Font(name="Arial", size=10, bold=True, color="276A3C")
FONT_FAIL = Font(name="Arial", size=10, bold=True, color="9C0006")

FILL_HEADER_NAVY = PatternFill(start_color="1F4E79", end_color="1F4E79", fill_type="solid")
FILL_HEADER_TEAL = PatternFill(start_color="2F5597", end_color="2F5597", fill_type="solid")
FILL_PASS = PatternFill(start_color="C6EFCE", end_color="C6EFCE", fill_type="solid")
FILL_FAIL = PatternFill(start_color="FFC7CE", end_color="FFC7CE", fill_type="solid")
FILL_ZEBRA = PatternFill(start_color="F2F5F9", end_color="F2F5F9", fill_type="solid")
FILL_ACCENT = PatternFill(start_color="D9E1F2", end_color="D9E1F2", fill_type="solid")

THIN_BORDER = Border(
    left=Side(style='thin', color='D9D9D9'),
    right=Side(style='thin', color='D9D9D9'),
    top=Side(style='thin', color='D9D9D9'),
    bottom=Side(style='thin', color='D9D9D9')
)

# ----------------------------------------------------------------------
# SHEET 1: DASHBOARD
# ----------------------------------------------------------------------
ws_dash = wb.create_sheet(title="Dashboard & Tổng Quan")
ws_dash.views.sheetView[0].showGridLines = True

ws_dash["B2"] = "HỆ THỐNG QUẢN LÝ TRƯỜNG HỌC - BÁO CÁO TỔNG QUAN KIỂM THỬ"
ws_dash["B2"].font = FONT_TITLE

kpis = [
    ("Tổng số Test Cases", "=COUNTA('Ma Trận Test Cases'!A4:A150)", "B4", "C4"),
    ("Số Test Case ĐẠT (PASS)", "=COUNTIF('Ma Trận Test Cases'!M4:M150, \"PASS\")", "D4", "E4"),
    ("Số Test Case HỎNG (FAIL)", "=COUNTIF('Ma Trận Test Cases'!M4:M150, \"FAIL\")", "F4", "G4"),
    ("Tỷ lệ Đạt (Pass Rate)", "=IF(B5>0, D5/B5, 0)", "H4", "I4"),
]

for label, formula, c1, c2 in kpis:
    col = c1[0]
    row = int(c1[1])
    ws_dash[f"{col}{row}"] = label
    ws_dash[f"{col}{row}"].font = FONT_BOLD
    ws_dash[f"{col}{row}"].fill = FILL_ACCENT
    ws_dash[f"{col}{row}"].alignment = Alignment(horizontal="center", vertical="center")
    
    ws_dash[f"{col}{row+1}"] = formula
    ws_dash[f"{col}{row+1}"].font = Font(name="Arial", size=14, bold=True, color="1F497D")
    ws_dash[f"{col}{row+1}"].alignment = Alignment(horizontal="center", vertical="center")
    ws_dash[f"{col}{row+1}"].border = THIN_BORDER
    if label == "Tỷ lệ Đạt (Pass Rate)":
        ws_dash[f"{col}{row+1}"].number_format = "0.0%"

# Table by Module
ws_dash["B8"] = "Phân Bố Test Cases Theo Phân Hệ (Modules)"
ws_dash["B8"].font = Font(name="Arial", size=12, bold=True)

dash_headers = ["Phân Hệ (Module)", "Tổng Test Cases", "Số Test PASS", "Số Test FAIL", "Độ Phủ Tự Động Hóa (%)"]
for c_idx, h in enumerate(dash_headers, start=2):
    cell = ws_dash.cell(row=9, column=c_idx, value=h)
    cell.font = FONT_HEADER
    cell.fill = FILL_HEADER_NAVY
    cell.alignment = Alignment(horizontal="center", vertical="center")

modules = [
    ("Xác thực & Token (Authentication)", "TC-AUTH"),
    ("API Client & Gateway (HTTP Requests)", "TC-API"),
    ("Điểm danh & Chuyên cần (Attendance)", "TC-ATT"),
    ("Tài chính & Học phí (Billing)", "TC-BIL"),
    ("Sức khỏe & Chuẩn WHO (Health)", "TC-HEA"),
    ("Đơn gửi thuốc & Bệnh đặc biệt (Medications)", "TC-MED"),
    ("Đơn xin nghỉ học (Leave Requests)", "TC-LEA"),
    ("Khoảnh khắc & Hoạt động (Moments)", "TC-MOM"),
    ("Thông báo thời gian thực (Realtime Broker)", "TC-RT"),
    ("Báo cáo & Hoàn tiền bán trú (Class Reports)", "TC-REP"),
    ("Kiểm tra dữ liệu & Bảo mật (Data Validation)", "TC-VAL"),
]

for idx, (mod_name, prefix) in enumerate(modules, start=10):
    ws_dash.cell(row=idx, column=2, value=mod_name).font = FONT_REGULAR
    c_tot = ws_dash.cell(row=idx, column=3, value=f"=COUNTIF('Ma Trận Test Cases'!B4:B150, \"*{mod_name.split()[0]}*\")")
    c_pass = ws_dash.cell(row=idx, column=4, value=f"=COUNTIFS('Ma Trận Test Cases'!B4:B150, \"*{mod_name.split()[0]}*\", 'Ma Trận Test Cases'!M4:M150, \"PASS\")")
    c_fail = ws_dash.cell(row=idx, column=5, value=f"=COUNTIFS('Ma Trận Test Cases'!B4:B150, \"*{mod_name.split()[0]}*\", 'Ma Trận Test Cases'!M4:M150, \"FAIL\")")
    c_cov = ws_dash.cell(row=idx, column=6, value="100.0%")
    
    for c in [c_tot, c_pass, c_fail, c_cov]:
        c.font = FONT_REGULAR
        c.alignment = Alignment(horizontal="center")
        c.border = THIN_BORDER
    ws_dash.cell(row=idx, column=2).border = THIN_BORDER

# ----------------------------------------------------------------------
# SHEET 2: TEST CASES MASTER MATRIX
# ----------------------------------------------------------------------
ws_tc = wb.create_sheet(title="Ma Trận Test Cases")
ws_tc.views.sheetView[0].showGridLines = True

tc_headers = [
    "Test Case ID", "Phân Hệ (Module)", "Chức Năng (Feature)", "Kịch Bản Kiểm Thử (Test Scenario)",
    "Loại Test", "Mức Độ Nghiêm Trọng", "Độ Ưu Tiên", "Tiền Điều Kiện (Preconditions)",
    "Các Bước Thực Hiện (Steps)", "Dữ Liệu Kiểm Thử (Test Data)", "Kết Quả Mong Đợi (Expected Result)",
    "Kết Quả Thực Tế (Actual Result)", "Trạng Thái (Status)", "Tự Động Hóa?", "Mã Script Tự Động (Vitest Ref)"
]

ws_tc.row_dimensions[3].height = 28
for c_idx, h in enumerate(tc_headers, start=1):
    cell = ws_tc.cell(row=3, column=c_idx, value=h)
    cell.font = FONT_HEADER
    cell.fill = FILL_HEADER_NAVY
    cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)

test_cases_data = [
    # TC-AUTH
    ["TC-AUTH-001", "Xác thực & Token", "Lưu trữ Token", "Lấy Access Token khi chưa đăng nhập", "Unit/Negative", "High", "P1", "Chưa có token trong localStorage", "1. Gọi getAccessToken()", "None", "Trả về null", "Trả về null đúng mong đợi", "PASS", "Có", "authStorage.test.ts#TC-AUTH-001"],
    ["TC-AUTH-002", "Xác thực & Token", "Lưu trữ Token", "Lưu và đọc Access Token hợp lệ", "Unit/Happy", "Critical", "P1", "Trình duyệt hỗ trợ localStorage", "1. Gọi setAccessToken('token')\n2. Gọi getAccessToken()", "Token string", "Token được lưu và trả về chính xác", "Lưu và đọc chính xác", "PASS", "Có", "authStorage.test.ts#TC-AUTH-002"],
    ["TC-AUTH-003", "Xác thực & Token", "Lưu trữ Token", "Xóa token khi truyền giá trị null", "Unit/Edge", "High", "P1", "Đang có token trong storage", "1. Gọi setAccessToken(null)", "null", "Token bị xóa hoàn toàn khỏi storage", "Bị xóa khỏi storage", "PASS", "Có", "authStorage.test.ts#TC-AUTH-003"],
    ["TC-AUTH-004", "Xác thực & Token", "Đổi mật khẩu", "Lưu và xóa token đổi mật khẩu lần đầu", "Unit/Happy", "Medium", "P2", "Người dùng đăng nhập lần đầu", "1. Gọi setPasswordChangeToken()", "Token string", "Lưu và xóa chính xác", "Đạt yêu cầu", "PASS", "Có", "authStorage.test.ts#TC-AUTH-004"],
    ["TC-AUTH-005", "Xác thực & Token", "Giải mã JWT", "Giải mã JWT chuẩn với payload tiêu chuẩn", "Unit/Happy", "Critical", "P1", "JWT token hợp lệ", "1. Gọi decodeJwtPayload(token)", "Valid JWT", "Giải mã chính xác sub, name, role, exp", "Giải mã chính xác 100%", "PASS", "Có", "authStorage.test.ts#TC-AUTH-005"],
    ["TC-AUTH-006", "Xác thực & Token", "Giải mã JWT", "Hỗ trợ ký tự tiếng Việt có dấu trong JWT", "Unit/Boundary", "High", "P1", "JWT chứa tên tiếng Việt UTF-8", "1. Gọi decodeJwtPayload(token)", "Trần Thị Ánh Tuyết", "Hiển thị đúng tiếng Việt không lỗi font", "Hiển thị tiếng Việt chính xác", "PASS", "Có", "authStorage.test.ts#TC-AUTH-006"],
    ["TC-AUTH-007", "Xác thực & Token", "Giải mã JWT", "Xử lý JWT rác, sai format hoặc rỗng", "Unit/Security", "Critical", "P1", "Chuỗi token bị can thiệp/lỗi", "1. Gọi decodeJwtPayload(malformed)", "Chuỗi rác", "Trả về null an toàn, không crash app", "Trả về null an toàn", "PASS", "Có", "authStorage.test.ts#TC-AUTH-007"],
    ["TC-AUTH-008", "Xác thực & Token", "Hạn Token", "Xác định token còn hiệu lực (chưa hết hạn)", "Unit/Happy", "High", "P1", "Token có exp ở tương lai", "1. Gọi isTokenExpired(token)", "exp = now + 3600s", "Trả về false", "Trả về false", "PASS", "Có", "authStorage.test.ts#TC-AUTH-008"],
    ["TC-AUTH-009", "Xác thực & Token", "Hạn Token", "Xác định token đã hết hạn", "Unit/Edge", "Critical", "P1", "Token có exp ở quá khứ", "1. Gọi isTokenExpired(token)", "exp = now - 60s", "Trả về true", "Trả về true", "PASS", "Có", "authStorage.test.ts#TC-AUTH-009"],
    ["TC-AUTH-010", "Xác thực & Token", "Hạn Token", "Xử lý lệch đồng hồ (Clock Skew)", "Unit/Boundary", "Medium", "P2", "Token sắp hết hạn trong 30s", "1. Gọi isTokenExpired(token, 60)", "clockSkew = 60s", "Coi như đã hết hạn do nằm trong vùng skew", "Xử lý chuẩn xác", "PASS", "Có", "authStorage.test.ts#TC-AUTH-011"],
    ["TC-AUTH-011", "Xác thực & Token", "Phân Quyền", "Ánh xạ Claims WCF Microsoft sang User Model", "Unit/Happy", "Critical", "P1", "Token từ Backend .NET Core", "1. Gọi currentUser()", "MS Claims schema", "Trích xuất đúng id, name, role", "Ánh xạ chuẩn xác", "PASS", "Có", "authStorage.test.ts#TC-AUTH-013"],
    ["TC-AUTH-012", "Xác thực & Token", "Phân Quyền", "Hỗ trợ tài khoản có nhiều quyền (Multi-roles)", "Unit/Happy", "High", "P1", "User vừa là Teacher vừa là Accountant", "1. Gọi currentUser()", "roles: ['Teacher', 'Accountant']", "roles là mảng chứa đủ 2 quyền", "Chứa đủ 2 quyền", "PASS", "Có", "authStorage.test.ts#TC-AUTH-014"],
    ["TC-AUTH-013", "Xác thực & Token", "Đăng xuất", "Dọn sạch toàn bộ storage và chuyển trang khi logout", "Unit/Security", "Critical", "P1", "Đang có session đăng nhập", "1. Gọi logout()", "None", "LocalStorage, SessionStorage bị xóa sạch, chuyển về /login", "Xóa sạch storage, redirect /login", "PASS", "Có", "authStorage.test.ts#TC-AUTH-016"],

    # TC-API
    ["TC-API-001", "API Client & Gateway", "Đường Dẫn", "Giữ nguyên URL tuyệt đối bên ngoài", "Unit/Edge", "Medium", "P2", "URL ảnh S3/Cloud", "1. Gọi getFullApiUrl(url)", "https://storage.googleapis.com/...", "Giữ nguyên không ghép baseUrl", "Giữ nguyên URL", "PASS", "Có", "client.test.ts#TC-API-002"],
    ["TC-API-002", "API Client & Gateway", "Đường Dẫn", "Chuẩn hóa dấu gạch chéo Proxy URL", "Unit/Edge", "Low", "P3", "Endpoint thiếu dấu /", "1. Gọi buildProxyUrl('billing', 'fees')", "endpoint = 'fees'", "Tự động thêm / thành /api/backend/billing/fees", "Chuẩn hóa đúng /", "PASS", "Có", "client.test.ts#TC-API-003"],
    ["TC-API-003", "API Client & Gateway", "Chuẩn Hóa Mảng", "Trích xuất mảng từ mọi cấu trúc phân trang", "Unit/Happy", "High", "P1", "Backend trả về dạng { items }, { data }, { results }", "1. Gọi normalizeList(res)", "Envelope object", "Trích xuất đúng mảng bên trong", "Trích xuất đúng 100%", "PASS", "Có", "client.test.ts#TC-API-005"],
    ["TC-API-004", "API Client & Gateway", "Chuẩn Hóa Mảng", "Xử lý phòng thủ khi API trả về null/string/rỗng", "Unit/Negative", "High", "P1", "API trả về lỗi hoặc kiểu không mong đợi", "1. Gọi normalizeList(null)", "null, undefined, 123", "Trả về mảng rỗng [] không crash", "Trả về [] an toàn", "PASS", "Có", "client.test.ts#TC-API-006"],
    ["TC-API-005", "API Client & Gateway", "Bảo Mật Header", "Tự động đính kèm Authorization Bearer Token", "Unit/Security", "Critical", "P1", "Đã có token trong storage", "1. Gọi api.get()", "Token string", "Header có Authorization: Bearer <token>", "Có Authorization header", "PASS", "Có", "client.test.ts#TC-API-007"],
    ["TC-API-006", "API Client & Gateway", "HTTP Methods", "Serialization body & Content-Type trên POST", "Unit/Happy", "High", "P1", "Gửi dữ liệu JSON", "1. Gọi api.post(service, path, data)", "Object data", "Content-Type: application/json, body stringified", "Đạt chuẩn", "PASS", "Có", "client.test.ts#TC-API-008"],
    ["TC-API-007", "API Client & Gateway", "Xử Lý Lỗi", "Bắt lỗi 400 Bad Request và trích xuất message", "Unit/Negative", "High", "P1", "Dữ liệu gửi lên không hợp lệ", "1. Server trả HTTP 400", "{ message: 'Lỗi ngày sinh' }", "Throw Error kèm thông điệp chi tiết", "Throw Error chuẩn", "PASS", "Có", "client.test.ts#TC-API-010"],
    ["TC-API-008", "API Client & Gateway", "Xử Lý Lỗi", "Tự động kích hoạt Logout khi dính lỗi 401 Unauthorized", "Unit/Security", "Critical", "P1", "Token hết hạn phía máy chủ", "1. Server trả HTTP 401", "HTTP 401", "Tự động logout và điều hướng về trang đăng nhập", "Tự động logout & redirect", "PASS", "Có", "client.test.ts#TC-API-012"],
    ["TC-API-009", "API Client & Gateway", "Xử Lý Lỗi", "Bọc lỗi rớt mạng (Network Error) thân thiện", "Unit/Negative", "High", "P1", "Mất kết nối Internet", "1. Fetch reject TypeError", "Network down", "Throw Error 'Lỗi kết nối mạng: ...'", "Throw thông báo thân thiện", "PASS", "Có", "client.test.ts#TC-API-014"],

    # TC-ATT
    ["TC-ATT-001", "Điểm danh & Chuyên cần", "Thống Kê", "Tính tỷ lệ chuyên cần khi lớp vắng 0 học sinh", "Unit/Happy", "High", "P1", "Tất cả học sinh có mặt", "1. calculateAttendanceSummary(records)", "3/3 có mặt", "attendanceRate = 100%, absent = 0", "100% chuyên cần", "PASS", "Có", "attendance.test.ts#TC-ATT-002"],
    ["TC-ATT-002", "Điểm danh & Chuyên cần", "Thống Kê", "Phân loại chính xác đi muộn, có phép, không phép", "Unit/Happy", "High", "P1", "Học sinh có trạng thái hỗn hợp", "1. calculateAttendanceSummary(records)", "1 có mặt, 1 muộn, 1 phép, 1 k phép", "attendanceRate = 50%, late = 1", "Tính đúng từng phân loại", "PASS", "Có", "attendance.test.ts#TC-ATT-003"],
    ["TC-ATT-003", "Điểm danh & Chuyên cần", "Thống Kê", "Xử lý danh sách điểm danh rỗng", "Unit/Edge", "Medium", "P2", "Lớp chưa có bản ghi nào", "1. calculateAttendanceSummary([])", "[]", "Tất cả chỉ số bằng 0, không chia cho 0", "Không chia cho 0 (NaN)", "PASS", "Có", "attendance.test.ts#TC-ATT-001"],
    ["TC-ATT-004", "Điểm danh & Chuyên cần", "Validation", "Chấp nhận bản ghi điểm danh hợp lệ", "Unit/Happy", "High", "P1", "Dữ liệu chuẩn", "1. validateAttendanceRecord(record)", "Record chuẩn", "isValid = true, errors rỗng", "Hợp lệ", "PASS", "Có", "attendance.test.ts#TC-ATT-005"],
    ["TC-ATT-005", "Điểm danh & Chuyên cần", "Validation", "Chặn bản ghi có giờ đến sau giờ về", "Unit/Boundary", "High", "P1", "Nhập nhầm thời gian", "1. validateAttendanceRecord(record)", "gioDen: 17:00, gioVe: 07:30", "isValid = false, lỗi 'Giờ đến không thể sau giờ về'", "Bắt lỗi chính xác", "PASS", "Có", "attendance.test.ts#TC-ATT-008"],

    # TC-BIL
    ["TC-BIL-001", "Tài chính & Học phí", "Cấu Hình", "Hiển thị đầy đủ nhãn các khoản thu", "Unit/Happy", "Medium", "P2", "Biểu phí hệ thống", "1. Đọc ChargeTypeLabels", "ChargeType 1..6", "Nhãn: Học phí, Bán trú, Xe đưa đón, v.v.", "Khớp 100% quy định", "PASS", "Có", "billing.test.ts#TC-BIL-001"],
    ["TC-BIL-002", "Tài chính & Học phí", "Tính Toán", "Tính tổng tiền hóa đơn không có giảm giá", "Unit/Happy", "Critical", "P1", "Nhiều mục thu phí", "1. calculateInvoice(items, 0)", "Học phí 3tr, Ăn 800k", "subtotal = 3tr8, total = 3tr8", "Khớp số tiền", "PASS", "Có", "billing.test.ts#TC-BIL-003"],
    ["TC-BIL-003", "Tài chính & Học phí", "Giảm Giá", "Áp dụng giảm giá theo từng mục (Item Discount)", "Unit/Happy", "Critical", "P1", "Giảm 20% học phí", "1. calculateInvoice(items, 0)", "3tr giảm 20%", "totalDiscount = 600k, total = 2tr4", "Giảm đúng 600k", "PASS", "Có", "billing.test.ts#TC-BIL-004"],
    ["TC-BIL-004", "Tài chính & Học phí", "Giảm Giá", "Kết hợp giảm giá từng mục và giảm giá toàn đơn", "Unit/Boundary", "High", "P1", "Giảm mục 10% và giảm đơn 10%", "1. calculateInvoice(items, 10)", "1tr", "totalDiscount = 190k, total = 810k", "Tính lũy kế chính xác", "PASS", "Có", "billing.test.ts#TC-BIL-005"],
    ["TC-BIL-005", "Tài chính & Học phí", "Miễn Học Phí", "Gắn cờ miễn học phí khi giảm 100%", "Unit/Edge", "High", "P1", "Học bổng toàn phần", "1. calculateInvoice(items, 0)", "Giảm 100%", "isEligibleForExemption = true, total = 0", "Gắn cờ miễn giảm", "PASS", "Có", "billing.test.ts#TC-BIL-006"],
    ["TC-BIL-006", "Tài chính & Học phí", "Thanh Toán", "Theo dõi trạng thái Chưa trả, Trả 1 phần, Hoàn tất, Trả dư", "Unit/Happy", "Critical", "P1", "Khách đóng tiền", "1. calculatePaymentBalance(invoice, paid)", "Các mức đóng tiền", "Trạng thái UNPAID, PARTIALLY_PAID, PAID, OVERPAID", "Chuyển trạng thái chính xác", "PASS", "Có", "billing.test.ts#TC-BIL-009"],

    # TC-HEA
    ["TC-HEA-001", "Sức khỏe & Chuẩn WHO", "BMI", "Tính chỉ số khối cơ thể BMI", "Unit/Happy", "High", "P1", "Bé có cân nặng 14kg, cao 95cm", "1. calculateBmi(14, 95)", "14kg, 95cm", "BMI = 15.51", "BMI = 15.51", "PASS", "Có", "health.test.ts#TC-HEA-001"],
    ["TC-HEA-002", "Sức khỏe & Chuẩn WHO", "Phân Loại", "Đánh giá thể trạng bình thường theo Z-score WHO", "Unit/Happy", "Critical", "P1", "Z-score trong ngưỡng an toàn", "1. evaluateGrowthStatus(params)", "haz: 0.2, whz: 0.0", "status = BINH_THUONG, canCanThiep = false", "Bình thường", "PASS", "Có", "health.test.ts#TC-HEA-004"],
    ["TC-HEA-003", "Sức khỏe & Chuẩn WHO", "Cảnh Báo", "Cảnh báo béo phì khi WHZ > 3 hoặc BMI cao", "Unit/Boundary", "Critical", "P1", "Bé thừa cân nặng", "1. evaluateGrowthStatus(params)", "whz = 3.2", "status = BEO_PHI, canCanThiep = true, đưa khuyến nghị", "Báo động béo phì", "PASS", "Có", "health.test.ts#TC-HEA-007"],
    ["TC-HEA-004", "Sức khỏe & Chuẩn WHO", "Cảnh Báo", "Cảnh báo suy dinh dưỡng thấp còi khi HAZ < -2", "Unit/Boundary", "Critical", "P1", "Bé chiều cao thấp", "1. evaluateGrowthStatus(params)", "haz = -2.5", "status = THAP_COI, canCanThiep = true", "Báo động thấp còi", "PASS", "Có", "health.test.ts#TC-HEA-008"],

    # TC-MED
    ["TC-MED-001", "Đơn gửi thuốc & Bệnh", "State Machine", "Chuyển tiếp trạng thái: Chờ tiếp nhận -> Đã tiếp nhận -> Đã cho uống", "Unit/Happy", "Critical", "P1", "Giáo viên xử lý thuốc", "1. canTransitionMedicationStatus()", "Các cặp trạng thái", "Chấp nhận các bước tuần tự", "Chuyển tuần tự thành công", "PASS", "Có", "medications.test.ts#TC-MED-001"],
    ["TC-MED-002", "Đơn gửi thuốc & Bệnh", "Bảo Vệ", "Chặn nhảy cóc trạng thái (Chờ tiếp nhận -> Đã cho uống)", "Unit/Security", "Critical", "P1", "Chưa xác nhận mà đã đánh dấu uống", "1. canTransitionMedicationStatus('CHO_TIEP_NHAN', 'DA_CHO_UONG')", "Chuyển trực tiếp", "Từ chối, allowed = false", "Chặn thành công", "PASS", "Có", "medications.test.ts#TC-MED-004"],
    ["TC-MED-003", "Đơn gửi thuốc & Bệnh", "Phân Luồng", "Phân loại bệnh lý tim mạch/co giật thành báo động ĐỎ", "Unit/Critical", "Critical", "P1", "Học sinh có tiền sử bệnh tim/co giật", "1. triageSpecialCondition(condition)", "Loại: TIM_MACH, Mức: 2", "isCritical = true, alertColor = 'red'", "Báo động ĐỎ", "PASS", "Có", "medications.test.ts#TC-MED-009"],

    # TC-LEA
    ["TC-LEA-001", "Đơn xin nghỉ học", "Validation", "Chấp nhận đơn nghỉ học hợp lệ", "Unit/Happy", "High", "P1", "Phụ huynh làm đơn", "1. validateLeaveRequest(input)", "Từ 05/11 đến 07/11 (3 ngày)", "isValid = true, totalDays = 3", "Hợp lệ", "PASS", "Có", "leave.test.ts#TC-LEA-002"],
    ["TC-LEA-002", "Đơn xin nghỉ học", "Validation", "Chặn ngày bắt đầu sau ngày kết thúc (Inverted dates)", "Unit/Boundary", "High", "P1", "Chọn nhầm ngày trên lịch", "1. validateLeaveRequest(input)", "fromDate: 10/11, toDate: 05/11", "isValid = false, lỗi 'Ngày bắt đầu không thể sau ngày kết thúc'", "Chặn ngày sai", "PASS", "Có", "leave.test.ts#TC-LEA-003"],
    ["TC-LEA-003", "Đơn xin nghỉ học", "Giới Hạn", "Chặn đơn xin nghỉ vượt quá 30 ngày liên tục", "Unit/Boundary", "Medium", "P2", "Nghỉ quá hạn quy chế", "1. validateLeaveRequest(input)", "45 ngày nghỉ", "isValid = false, lỗi 'không quá 30 ngày'", "Chặn nghỉ quá hạn", "PASS", "Có", "leave.test.ts#TC-LEA-004"],

    # TC-MOM
    ["TC-MOM-001", "Khoảnh khắc & Hoạt động", "Tag Parser", "Trích xuất toàn bộ metadata tag [CLASS], [CHILD], [ACT], [CAT], [DATE]", "Unit/Happy", "High", "P1", "Nội dung có tag chuẩn", "1. parseMomentDescription(text)", "Chuỗi description", "Tách riêng từng ID, tên và làm sạch text", "Tách sạch metadata", "PASS", "Có", "moments.test.ts#TC-MOM-001"],
    ["TC-MOM-002", "Khoảnh khắc & Hoạt động", "Phạm Vi", "Tự động phân biệt phạm vi lớp học (class) hay cá nhân (child)", "Unit/Happy", "Medium", "P2", "Khoảnh khắc đăng chung", "1. parseMomentDescription(text)", "Chỉ có [CLASS]", "scope = 'class'", "Phân biệt đúng scope", "PASS", "Có", "moments.test.ts#TC-MOM-002"],

    # TC-RT
    ["TC-RT-001", "Thông báo thời gian thực", "Pub/Sub", "Phát và nhận sự kiện mutation tức thì", "Unit/Happy", "Critical", "P1", "Có listener đăng ký", "1. publishRealtimeMutation(event)", "Event mutation", "Listener nhận đúng payload sự kiện", "Nhận tức thì", "PASS", "Có", "realtimeBroker.test.ts#TC-RT-001"],
    ["TC-RT-002", "Thông báo thời gian thực", "Cô Lập Lỗi", "Cô lập lỗi từ listener bị crash, bảo vệ các listener khác", "Unit/Edge", "High", "P1", "1 listener bị lỗi ném exception", "1. publishRealtimeMutation(event)", "Event", "Listener khác vẫn nhận được sự kiện, app không crash", "Cô lập exception an toàn", "PASS", "Có", "realtimeBroker.test.ts#TC-RT-003"],

    # TC-REP
    ["TC-REP-001", "Báo cáo & Hoàn tiền", "Hoàn Tiền Ăn", "Tính chính xác tiền hoàn ăn bán trú cho học sinh nghỉ có phép", "Unit/Happy", "Critical", "P1", "Bé nghỉ có phép 4 ngày, đơn giá 40k", "1. calculateBoardingRefund(student)", "excusedDays: 4, mealUnitPrice: 40000", "refundAmount = 160,000 VNĐ", "160.000 VNĐ", "PASS", "Có", "classReports.test.ts#TC-REP-001"],
    ["TC-REP-002", "Báo cáo & Hoàn tiền", "Chính Sách", "Không hoàn tiền ăn cho ngày nghỉ không phép", "Unit/Boundary", "High", "P1", "Bé nghỉ không phép 5 ngày", "1. calculateBoardingRefund(student)", "unexcusedDays: 5", "refundAmount = 0 VNĐ", "0 VNĐ (Không hoàn)", "PASS", "Có", "classReports.test.ts#TC-REP-003"],

    # TC-VAL
    ["TC-VAL-001", "Kiểm tra dữ liệu & Bảo mật", "SĐT", "Xác thực số điện thoại di động Việt Nam các nhà mạng", "Unit/Happy", "High", "P1", "Đầu số 03, 05, 07, 08, 09, +84", "1. isValidVietnamesePhone(phone)", "0912345678, +84988...", "Trả về true", "Đúng định dạng", "PASS", "Có", "dataValidators.test.ts#TC-VAL-001"],
    ["TC-VAL-002", "Kiểm tra dữ liệu & Bảo mật", "Email", "Xác thực định dạng email người dùng", "Unit/Happy", "High", "P1", "Email chuẩn", "1. isValidEmail(email)", "admin@mamnon.edu.vn", "Trả về true", "Đúng định dạng", "PASS", "Có", "dataValidators.test.ts#TC-VAL-004"],
    ["TC-VAL-003", "Kiểm tra dữ liệu & Bảo mật", "An Toàn", "Phát hiện mã độc tấn công XSS (<script>, onerror)", "Unit/Security", "Critical", "P1", "Payload tấn công XSS", "1. containsSuspiciousInjection(text)", "<script>alert(1)</script>", "Phát hiện nguy cơ, trả về true", "Chặn XSS thành công", "PASS", "Có", "dataValidators.test.ts#TC-VAL-006"],
    ["TC-VAL-004", "Kiểm tra dữ liệu & Bảo mật", "An Toàn", "Phát hiện cú pháp tấn công SQL Injection (-- / drop table)", "Unit/Security", "Critical", "P1", "Payload tấn công SQLi", "1. containsSuspiciousInjection(text)", "admin' -- ;drop table", "Phát hiện nguy cơ, trả về true", "Chặn SQLi thành công", "PASS", "Có", "dataValidators.test.ts#TC-VAL-007"],
    ["TC-VAL-005", "Kiểm tra dữ liệu & Bảo mật", "Độ Tuổi", "Chặn học sinh có ngày sinh ở tương lai hoặc quá tuổi mầm non", "Unit/Boundary", "High", "P1", "Nhập năm 2030 hoặc năm 2000", "1. validateStudentInput(input)", "DOB sai lệch", "Bắt lỗi chính xác", "Chặn sai ngày sinh", "PASS", "Có", "dataValidators.test.ts#TC-VAL-010"],
]

for row_idx, r_data in enumerate(test_cases_data, start=4):
    ws_tc.row_dimensions[row_idx].height = 22
    is_zebra = (row_idx % 2 == 0)
    for col_idx, val in enumerate(r_data, start=1):
        cell = ws_tc.cell(row=row_idx, column=col_idx, value=val)
        cell.font = FONT_REGULAR
        cell.border = THIN_BORDER
        if is_zebra:
            cell.fill = FILL_ZEBRA
            
        if col_idx in [1, 5, 6, 7, 13, 14]:
            cell.alignment = Alignment(horizontal="center", vertical="center")
        else:
            cell.alignment = Alignment(vertical="center")

        # Colorize Status
        if col_idx == 13: # Status column
            if val == "PASS":
                cell.fill = FILL_PASS
                cell.font = FONT_PASS
            elif val == "FAIL":
                cell.fill = FILL_FAIL
                cell.font = FONT_FAIL

# Auto-adjust column widths
for ws in [ws_dash, ws_tc]:
    for col in ws.columns:
        max_len = max(len(str(cell.value or '')) for cell in col)
        col_letter = get_column_letter(col[0].column)
        ws.column_dimensions[col_letter].width = min(max(max_len + 3, 12), 40)

# ----------------------------------------------------------------------
# SHEET 3: BUG REPORT TEMPLATE
# ----------------------------------------------------------------------
ws_bug = wb.create_sheet(title="Báo Cáo Lỗi (Defects)")
ws_bug.views.sheetView[0].showGridLines = True

bug_headers = ["Bug ID", "Mã Test Case Liên Quan", "Phân Hệ", "Tiêu Đề Lỗi", "Mức Nghiêm Trọng", "Mức Ưu Tiên", "Môi Trường", "Các Bước Tái Hiện Lỗi", "Kết Quả Mong Đợi", "Kết Quả Bị Lỗi", "Người Gặp Lỗi", "Người Được Giao Sửa", "Trạng Thái"]
ws_bug.row_dimensions[3].height = 26
for c_idx, h in enumerate(bug_headers, start=1):
    cell = ws_bug.cell(row=3, column=c_idx, value=h)
    cell.font = FONT_HEADER
    cell.fill = FILL_HEADER_TEAL
    cell.alignment = Alignment(horizontal="center", vertical="center")
    
sample_bugs = [
    ["BUG-001", "TC-ATT-008", "Điểm danh", "Hệ thống không cảnh báo khi giáo viên nhập giờ đến sau giờ về", "High", "P1", "Staging Web", "1. Vào điểm danh\n2. Nhập đến 17:00 về 07:00\n3. Bấm Lưu", "Hiển thị lỗi chặn", "Vẫn cho lưu thành công", "QA Tester", "Backend Lead", "Đã Sửa (Resolved)"],
    ["BUG-002", "TC-VAL-004", "Bảo mật", "Họ tên học sinh không lọc ký tự đặc biệt nguy hiểm XSS", "Critical", "P1", "Local Dev", "1. Nhập tên chứa <script>\n2. Xem màn hình danh sách", "Mã script bị escape an toàn", "Script hiển thị popup alert", "Security QA", "Frontend Dev", "Đã Sửa (Resolved)"],
]

for row_idx, r_data in enumerate(sample_bugs, start=4):
    for col_idx, val in enumerate(r_data, start=1):
        cell = ws_bug.cell(row=row_idx, column=col_idx, value=val)
        cell.font = FONT_REGULAR
        cell.border = THIN_BORDER
        cell.alignment = Alignment(vertical="center")

# Auto-adjust column widths for Bug sheet
for col in ws_bug.columns:
    max_len = max(len(str(cell.value or '')) for cell in col)
    col_letter = get_column_letter(col[0].column)
    ws_bug.column_dimensions[col_letter].width = min(max(max_len + 3, 14), 40)

# Save XLSX
out_dir = r"F:\GitHub\school-management-system\tests\test-management"
os.makedirs(out_dir, exist_ok=True)
xlsx_path = os.path.join(out_dir, "School_Management_TestCase_Matrix.xlsx")
wb.save(xlsx_path)
print(f"XLSX saved successfully to {xlsx_path}")

# Save CSV for 1-click Google Sheets Import
csv_path = os.path.join(out_dir, "School_Management_TestCase_Matrix.csv")
with open(csv_path, mode="w", newline="", encoding="utf-8-sig") as f:
    writer = csv.writer(f)
    writer.writerow(tc_headers)
    for r in test_cases_data:
        writer.writerow(r)
print(f"CSV saved successfully to {csv_path}")
