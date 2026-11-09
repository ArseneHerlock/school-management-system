# QUY TRÌNH QUẢN LÝ KIỂM THỬ CHUẨN DOANH NGHIỆP TRÊN GOOGLE SHEETS
*(Dành cho dự án Hệ Thống Quản Lý Trường Học - School Management System)*

---

## 1. Giới Thiệu & Mục Đích
Tài liệu này định nghĩa quy trình chuẩn hóa kiểm thử thủ công và tự động hóa (Manual & Automated Testing) bằng **Google Sheets** nhằm thay thế các giải pháp trả phí đắt đỏ (như Jira Xray, Zephyr Scale, TestRail) khi doanh nghiệp hoặc nhóm phát triển chưa có bản quyền.

Tệp bảng tính chuẩn đi kèm gồm 2 định dạng đặt tại thư mục:
* **Excel chuẩn đa trang:** [`tests/test-management/School_Management_TestCase_Matrix.xlsx`](file:///F:/GitHub/school-management-system/tests/test-management/School_Management_TestCase_Matrix.xlsx)
* **CSV tải trực tiếp:** [`tests/test-management/School_Management_TestCase_Matrix.csv`](file:///F:/GitHub/school-management-system/tests/test-management/School_Management_TestCase_Matrix.csv)

---

## 2. Hướng Dẫn Import Lên Google Sheets (1 Bước Duy Nhất)

### Cách 1: Tải trực tiếp file `.xlsx` lên Google Drive (Khuyên Dùng)
1. Truy cập vào **Google Drive** của bạn.
2. Kéo thả file `School_Management_TestCase_Matrix.xlsx` vào Google Drive.
3. Nhấp đúp chuột vào file và chọn **"Mở bằng Google Trang tính" (Open with Google Sheets)**.
4. *Toàn bộ định dạng bảng màu, định dạng có điều kiện (Conditional Formatting), các công thức hàm KPI `=COUNTIF`, `=COUNTA` đều hoạt động 100%.*

### Cách 2: Nhập qua file `.csv`
1. Mở một Google Sheet trống.
2. Chọn **Tệp (File)** > **Nhập (Import)** > **Tải lên (Upload)** > Chọn `School_Management_TestCase_Matrix.csv`.
3. Chọn vị trí: **Thay thế trang tính hiện tại** > Bấm **Nhập dữ liệu**.

---

## 3. Cấu Trúc Các Trang Tính Chuẩn Hóa

### Trang 1: `Dashboard & Tổng Quan`
* **KPIs tổng thể:** Tổng số Test Cases, Số lượng PASS, Số lượng FAIL, Tỷ lệ đạt (Pass Rate %).
* **Bảng tiến độ theo Phân hệ (Module breakdown):** Thống kê tự động theo công thức cho từng phân hệ (Auth, API, Attendance, Billing, Health, Medications, Leave, Moments, Realtime, Reports, Data Validation).

### Trang 2: `Ma Trận Test Cases (Master Test Cases)`
Gồm 15 cột tiêu chuẩn quốc tế (ISTQB Standard):
1. **Test Case ID:** Mã định danh duy nhất (ví dụ: `TC-AUTH-001`, `TC-BIL-002`).
2. **Phân Hệ (Module):** Tên phân hệ chức năng.
3. **Chức Năng (Feature):** Tính năng con cần kiểm thử.
4. **Kịch Bản Kiểm Thử (Test Scenario):** Mô tả tóm tắt mục tiêu kiểm thử.
5. **Loại Test (Test Type):** `Unit`, `Functional`, `Boundary`, `Security`, `Negative`, `Happy`.
6. **Mức Độ Nghiêm Trọng (Severity):** `Critical`, `High`, `Medium`, `Low`.
7. **Độ Ưu Tiên (Priority):** `P1` (Phải chạy trước), `P2`, `P3`.
8. **Tiền Điều Kiện (Preconditions):** Dữ liệu/môi trường cần có trước khi test.
9. **Các Bước Thực Hiện (Steps):** Từng bước thao tác rõ ràng.
10. **Dữ Liệu Kiểm Thử (Test Data):** Giá trị đầu vào cụ thể.
11. **Kết Quả Mong Đợi (Expected Result):** Hệ thống phản hồi thế nào là đúng.
12. **Kết Quả Thực Tế (Actual Result):** Kết quả thực tế khi chạy test.
13. **Trạng Thái (Status):** `PASS` (Xanh lục), `FAIL` (Đỏ hồng), `BLOCKED`, `UNTESTED`.
14. **Tự Động Hóa (Automated?):** `Có` hoặc `Chưa`.
15. **Mã Script Tự Động (Vitest Ref):** Đường dẫn tới file test case tương ứng trong thư mục `tests/src/`.

### Trang 3: `Báo Cáo Lỗi (Defects)`
Dùng khi Tester phát hiện bug:
* `Bug ID`: `BUG-001`, `BUG-002`...
* `Mã Test Case Liên Quan`: Liên kết ngược lại `Test Case ID` bị fail (Traceability).
* `Môi Trường`: Local / Staging / Production.
* `Các Bước Tái Hiện (Steps to Reproduce)` & `Kết Quả Bị Lỗi`.
* `Người Giao Sửa (Assignee)` & `Trạng Thái (Open / In-Progress / Resolved / Closed)`.

---

## 4. Quy Ước Đặt Mã Test Case (ID Convention)

| Tiền Tố | Phân Hệ Tương Ứng | File Vitest Tương Ứng |
| :--- | :--- | :--- |
| `TC-AUTH-xxx` | Xác thực, Token JWT, Phân quyền | [`src/authStorage.test.ts`](file:///F:/GitHub/school-management-system/tests/src/authStorage.test.ts) |
| `TC-API-xxx` | API Client, Proxy, HTTP Verbs, Lỗi mạng | [`src/client.test.ts`](file:///F:/GitHub/school-management-system/tests/src/client.test.ts) |
| `TC-ATT-xxx` | Điểm danh học sinh, thống kê chuyên cần | [`src/attendance.test.ts`](file:///F:/GitHub/school-management-system/tests/src/attendance.test.ts) |
| `TC-BIL-xxx` | Học phí, biểu phí, miễn giảm, thanh toán | [`src/billing.test.ts`](file:///F:/GitHub/school-management-system/tests/src/billing.test.ts) |
| `TC-HEA-xxx` | Sức khỏe, BMI, Z-score chuẩn WHO | [`src/health.test.ts`](file:///F:/GitHub/school-management-system/tests/src/health.test.ts) |
| `TC-MED-xxx` | Gửi thuốc, bệnh mãn tính đặc biệt | [`src/medications.test.ts`](file:///F:/GitHub/school-management-system/tests/src/medications.test.ts) |
| `TC-LEA-xxx` | Đơn xin nghỉ phép, duyệt nghỉ | [`src/leave.test.ts`](file:///F:/GitHub/school-management-system/tests/src/leave.test.ts) |
| `TC-MOM-xxx` | Khoảnh khắc, gắn thẻ metadata tags | [`src/moments.test.ts`](file:///F:/GitHub/school-management-system/tests/src/moments.test.ts) |
| `TC-RT-xxx` | Pub/Sub thông báo thời gian thực | [`src/realtimeBroker.test.ts`](file:///F:/GitHub/school-management-system/tests/src/realtimeBroker.test.ts) |
| `TC-REP-xxx` | Báo cáo lớp & Hoàn tiền bán trú | [`src/classReports.test.ts`](file:///F:/GitHub/school-management-system/tests/src/classReports.test.ts) |
| `TC-VAL-xxx` | Kiểm tra dữ liệu & Chặn tấn công XSS/SQLi | [`src/dataValidators.test.ts`](file:///F:/GitHub/school-management-system/tests/src/dataValidators.test.ts) |

---

## 5. Quy Trình Vận Hành Hàng Ngày Trong Nhóm (Day-to-day Workflow)

```mermaid
flowchart LR
    A["Viết User Story & Nghiệp Vụ"] --> B["QA Viết Test Case trên Google Sheets"]
    B --> C["Developer Code & Viết Unit Test Vitest"]
    C --> D["Chạy Vitest Local & Đo Coverage ≥ 80%"]
    D --> E["Tạo Pull Request -> CI/CD GitHub Actions chạy tự động"]
    E --> F["Cập nhật trạng thái PASS/FAIL lên Google Sheets Dashboard"]
```

1. **Thiết kế kịch bản:** Trước khi dev code một tính năng mới, QA mở trang `Ma Trận Test Cases` trên Google Sheets để định nghĩa các kịch bản kiểm thử (gồm cả trường hợp thành công, biên, lỗi, bảo mật).
2. **Phát triển & Viết Test:** Developer căn cứ vào các `Test Case ID` trong sheet để viết mã nguồn và các unit test Vitest tương ứng trong `tests/src/`.
3. **CI/CD Tự Động:** Mỗi khi Push code hoặc tạo Pull Request, GitHub Actions sẽ tự động kích hoạt workflow kiểm thử toàn bộ `108+` test cases.
4. **Báo cáo kết quả:** Nếu có test case fail, hệ thống chặn merge code và ghi nhận lỗi vào tab `Báo Cáo Lỗi (Defects)`.
