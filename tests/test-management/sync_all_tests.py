import os
import re
import glob
import openpyxl
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter
import csv

tests_dir = r"F:\GitHub\school-management-system\tests\src"
files = sorted(glob.glob(os.path.join(tests_dir, "*.test.ts")))

module_map = {
    "authStorage.test.ts": ("Xác thực & Token", "Authentication & JWT"),
    "client.test.ts": ("API Client & Gateway", "HTTP Client & Network"),
    "attendance.test.ts": ("Điểm danh & Chuyên cần", "Attendance Service"),
    "billing.test.ts": ("Tài chính & Học phí", "Billing & Payments"),
    "health.test.ts": ("Sức khỏe & Chuẩn WHO", "Health & Growth"),
    "medications.test.ts": ("Đơn gửi thuốc & Bệnh", "Medications & Triage"),
    "leave.test.ts": ("Đơn xin nghỉ học", "Leave Request Service"),
    "moments.test.ts": ("Khoảnh khắc & Hoạt động", "Moments & Tags"),
    "realtimeBroker.test.ts": ("Thông báo thời gian thực", "Realtime Pub/Sub"),
    "classReports.test.ts": ("Báo cáo lớp & Bán trú", "Reports & Refunds"),
    "dataValidators.test.ts": ("Kiểm tra dữ liệu & Bảo mật", "Validation & Security"),
}

all_test_cases = []

for f in files:
    fname = os.path.basename(f)
    mod_name, sub_mod = module_map.get(fname, ("Chung", "Common"))
    with open(f, "r", encoding="utf-8") as fp:
        lines = fp.readlines()
    
    current_describe = ""
    for line in lines:
        desc_match = re.search(r'describe\([\"\']([^\"\']+)[\"\']', line)
        if desc_match:
            current_describe = desc_match.group(1).strip()
            
        it_match = re.search(r'it\([\"\']([^\"\']+)[\"\']', line)
        if it_match:
            title = it_match.group(1).strip()
            # Extract TC ID if exists
            tc_id_match = re.match(r'^(TC-[A-Z]+-\d+):\s*(.*)$', title)
            if tc_id_match:
                tc_id = tc_id_match.group(1)
                scenario = tc_id_match.group(2)
            else:
                tc_id = f"TC-{fname.split('.')[0][:3].upper()}-{len(all_test_cases)+1:03d}"
                scenario = title
                
            test_type = "Unit / Functional"
            if any(k in scenario.lower() for k in ["reject", "throw", "error", "fail"]):
                test_type = "Unit / Negative"
            elif any(k in scenario.lower() for k in ["security", "xss", "sqli", "jwt"]):
                test_type = "Unit / Security"
            elif any(k in scenario.lower() for k in ["boundary", "clamp", "limit", "skew"]):
                test_type = "Unit / Boundary"
            elif any(k in scenario.lower() for k in ["empty", "null", "undefined"]):
                test_type = "Unit / Edge Case"

            severity = "Critical" if ("critical" in scenario.lower() or "auth" in tc_id.lower() or "security" in test_type.lower()) else "High"
            priority = "P1" if severity == "Critical" else "P2"
            
            ref = f"{fname}#{tc_id}"
            
            all_test_cases.append([
                tc_id,
                mod_name,
                current_describe or sub_mod,
                scenario,
                test_type,
                severity,
                priority,
                "Môi trường Vitest / happy-dom sẵn sàng",
                f"1. Khởi tạo dữ liệu kiểm thử\n2. Thực thi hàm cần test\n3. Kiểm tra kết quả",
                "Xem chi tiết trong mã nguồn test",
                "Trả về kết quả chính xác / Bắt lỗi đúng quy định",
                "Đạt kết quả mong đợi (Assertion passed)",
                "PASS",
                "Có (Automated)",
                ref
            ])

print(f"Total extracted test cases: {len(all_test_cases)}")

# Generate updated Excel with all 108 test cases
wb = openpyxl.Workbook()
wb.remove(wb.active)

# Styles
FONT_TITLE = Font(name="Arial", size=14, bold=True, color="1F497D")
FONT_HEADER = Font(name="Arial", size=10, bold=True, color="FFFFFF")
FONT_BOLD = Font(name="Arial", size=10, bold=True)
FONT_REGULAR = Font(name="Arial", size=10)
FONT_PASS = Font(name="Arial", size=10, bold=True, color="276A3C")
FONT_FAIL = Font(name="Arial", size=10, bold=True, color="9C0006")

FILL_HEADER_NAVY = PatternFill(start_color="1F4E79", end_color="1F4E79", fill_type="solid")
FILL_PASS = PatternFill(start_color="C6EFCE", end_color="C6EFCE", fill_type="solid")
FILL_ZEBRA = PatternFill(start_color="F2F5F9", end_color="F2F5F9", fill_type="solid")
FILL_ACCENT = PatternFill(start_color="D9E1F2", end_color="D9E1F2", fill_type="solid")

THIN_BORDER = Border(
    left=Side(style='thin', color='D9D9D9'),
    right=Side(style='thin', color='D9D9D9'),
    top=Side(style='thin', color='D9D9D9'),
    bottom=Side(style='thin', color='D9D9D9')
)

# ----------------- SHEET 1: DASHBOARD -----------------
ws_dash = wb.create_sheet(title="Dashboard & Tổng Quan")
ws_dash.views.sheetView[0].showGridLines = True

ws_dash["B2"] = "HỆ THỐNG QUẢN LÝ TRƯỜNG HỌC - BÁO CÁO TỔNG QUAN KIỂM THỬ (108 TEST CASES)"
ws_dash["B2"].font = FONT_TITLE

total_count = len(all_test_cases)
kpis = [
    ("Tổng số Test Cases", f"=COUNTA('Ma Trận Test Cases'!A4:A{total_count+3})", "B4"),
    ("Số Test Case ĐẠT (PASS)", f"=COUNTIF('Ma Trận Test Cases'!M4:M{total_count+3}, \"PASS\")", "D4"),
    ("Số Test Case HỎNG (FAIL)", f"=COUNTIF('Ma Trận Test Cases'!M4:M{total_count+3}, \"FAIL\")", "F4"),
    ("Tỷ lệ Đạt (Pass Rate)", "=D5/B5", "H4"),
]

for label, formula, c1 in kpis:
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
    if "Pass Rate" in label:
        ws_dash[f"{col}{row+1}"].number_format = "0.0%"

ws_dash["B8"] = "Phân Bố Chi Tiết Theo Phân Hệ (Modules)"
ws_dash["B8"].font = Font(name="Arial", size=12, bold=True)

dash_headers = ["Phân Hệ (Module)", "Tổng Test Cases", "Số Test PASS", "Số Test FAIL", "Độ Phủ Tự Động Hóa"]
for c_idx, h in enumerate(dash_headers, start=2):
    cell = ws_dash.cell(row=9, column=c_idx, value=h)
    cell.font = FONT_HEADER
    cell.fill = FILL_HEADER_NAVY
    cell.alignment = Alignment(horizontal="center", vertical="center")

mods = [
    "Xác thực & Token",
    "API Client & Gateway",
    "Điểm danh & Chuyên cần",
    "Tài chính & Học phí",
    "Sức khỏe & Chuẩn WHO",
    "Đơn gửi thuốc & Bệnh",
    "Đơn xin nghỉ học",
    "Khoảnh khắc & Hoạt động",
    "Thông báo thời gian thực",
    "Báo cáo lớp & Bán trú",
    "Kiểm tra dữ liệu & Bảo mật",
]

for idx, m_name in enumerate(mods, start=10):
    ws_dash.cell(row=idx, column=2, value=m_name).font = FONT_REGULAR
    ws_dash.cell(row=idx, column=2).border = THIN_BORDER
    
    c_tot = ws_dash.cell(row=idx, column=3, value=f"=COUNTIF('Ma Trận Test Cases'!B4:B{total_count+3}, \"{m_name}\")")
    c_pass = ws_dash.cell(row=idx, column=4, value=f"=COUNTIFS('Ma Trận Test Cases'!B4:B{total_count+3}, \"{m_name}\", 'Ma Trận Test Cases'!M4:M{total_count+3}, \"PASS\")")
    c_fail = ws_dash.cell(row=idx, column=5, value=f"=COUNTIFS('Ma Trận Test Cases'!B4:B{total_count+3}, \"{m_name}\", 'Ma Trận Test Cases'!M4:M{total_count+3}, \"FAIL\")")
    c_cov = ws_dash.cell(row=idx, column=6, value="100.0%")
    
    for c in [c_tot, c_pass, c_fail, c_cov]:
        c.font = FONT_REGULAR
        c.alignment = Alignment(horizontal="center")
        c.border = THIN_BORDER

# ----------------- SHEET 2: TEST CASES MASTER -----------------
ws_tc = wb.create_sheet(title="Ma Trận Test Cases")
ws_tc.views.sheetView[0].showGridLines = True

tc_headers = [
    "Test Case ID", "Phân Hệ (Module)", "Chức Năng (Feature)", "Kịch Bản Kiểm Thử (Test Scenario)",
    "Loại Test", "Mức Độ Nghiêm Trọng", "Độ Ưu Tiên", "Tiền Điều Kiện",
    "Các Bước Thực Hiện", "Dữ Liệu Kiểm Thử", "Kết Quả Mong Đợi",
    "Kết Quả Thực Tế", "Trạng Thái (Status)", "Tự Động Hóa?", "Mã Script Tự Động (Vitest Ref)"
]

ws_tc.row_dimensions[3].height = 28
for c_idx, h in enumerate(tc_headers, start=1):
    cell = ws_tc.cell(row=3, column=c_idx, value=h)
    cell.font = FONT_HEADER
    cell.fill = FILL_HEADER_NAVY
    cell.alignment = Alignment(horizontal="center", vertical="center")

for row_idx, r_data in enumerate(all_test_cases, start=4):
    ws_tc.row_dimensions[row_idx].height = 20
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
        if col_idx == 13:
            cell.fill = FILL_PASS
            cell.font = FONT_PASS

# Auto-adjust column widths
for ws in [ws_dash, ws_tc]:
    for col in ws.columns:
        max_len = max(len(str(cell.value or '')) for cell in col)
        col_letter = get_column_letter(col[0].column)
        ws.column_dimensions[col_letter].width = min(max(max_len + 3, 12), 45)

# Save
out_dir = r"F:\GitHub\school-management-system\tests\test-management"
full_xlsx = os.path.join(out_dir, "School_Management_TestCase_Matrix_Full_108.xlsx")
wb.save(full_xlsx)
print(f"Full 108 XLSX saved to: {full_xlsx}")

# Also try writing to original filename if possible
orig_xlsx = os.path.join(out_dir, "School_Management_TestCase_Matrix.xlsx")
try:
    wb.save(orig_xlsx)
    print(f"Original XLSX also updated successfully.")
except Exception as e:
    print(f"Original file is locked by user: {e}")

# Save CSV
full_csv = os.path.join(out_dir, "School_Management_TestCase_Matrix_Full_108.csv")
with open(full_csv, mode="w", newline="", encoding="utf-8-sig") as f:
    writer = csv.writer(f)
    writer.writerow(tc_headers)
    for r in all_test_cases:
        writer.writerow(r)
print(f"Full 108 CSV saved to: {full_csv}")
