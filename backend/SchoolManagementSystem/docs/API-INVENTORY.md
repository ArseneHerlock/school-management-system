# Backend API Inventory

Generated from the controllers in this source package. All protected controllers require a JWT unless explicitly marked public.

## AttendanceService — DiemDanhController
- Base route: `api/[controller]`
- Access: `JWT required`
  - [HttpPost("den")]
  - [HttpPost("ve")]
  - [HttpGet("today/{hocSinhId:guid}")]
  - [HttpGet("history/{hocSinhId:guid}")]
  - [HttpGet("monthly/{hocSinhId:guid}")]
  - [HttpGet("thongke/{hocSinhId:guid}")]

## AuthService — AuthController
- Base route: `api/[controller]`
- Access: `JWT required`
  - [HttpPost("login")]
  - [HttpPost("users")]
  - [HttpPut("users/{userId}/role")]
  - [HttpPut("users/{userId}/status")]
  - [HttpPut("users/{userId}/password")]
  - [HttpPut("users/{userId}/reset-password")]
  - [HttpPost("change-initial-password")]

## BillingService — BillingController
- Base route: `api/billing`
- Access: `JWT required`
  - [HttpGet]
  - [HttpPost]

## BillingService — FeeController
- Base route: `api/billing/fees`
- Access: `JWT required`

## BillingService — InvoiceController
- Base route: `api/billing/invoices`
- Access: `JWT required`
  - [HttpGet]

## BillingService — PaymentController
- Base route: `api/billing/payments`
- Access: `JWT required`
  - [HttpGet]

## BillingService — RefundController
- Base route: `api/billing/refunds`
- Access: `JWT required`
  - [HttpGet]

## ClassService — LopController
- Base route: `api/[controller]`
- Access: `JWT required`
  - [HttpGet]
  - [HttpGet("{id:guid}")]
  - [HttpGet("{id:guid}/hoc-sinh")]
  - [HttpPost]
  - [HttpPut("{id:guid}")]
  - [HttpDelete("{id:guid}")]
  - [HttpPost("{id:guid}/hoc-sinh")]

## CommunicationService — ConversationsController
- Base route: `api/[controller]`
- Access: `JWT required`
  - [HttpPost]
  - [HttpGet("{messageConversationId:guid}")]

## CommunicationService — MessagesController
- Base route: `api/[controller]`
- Access: `JWT required`
  - [HttpPost]
  - [HttpGet("conversation/{messageConversationId:guid}")]

## GradeService — GradesController
- Base route: `api/grades`
- Access: `JWT required`
  - [HttpGet]
  - [HttpGet("{id}")]
  - [HttpPost]
  - [HttpPut("{id}")]
  - [HttpDelete("{id}")]

## HealthService — SucKhoeController
- Base route: `api/[controller]`
- Access: `JWT required`
  - [HttpPost]
  - [HttpPost("hang-loat")]
  - [HttpGet("{id:guid}")]
  - [HttpGet("lich-su/{hocSinhId:guid}")]
  - [HttpPost("ca-lop")]
  - [HttpPost("bmi")]
  - [HttpPut("{id:guid}")]
  - [HttpDelete("{id:guid}")]

## MediaService — MediaController
- Base route: `api/media`
- Access: `JWT required`
  - [HttpPost("upload")]
  - [HttpGet("{id:guid}")]
  - [HttpDelete("{id:guid}")]

## NewsService — NewsController
- Base route: `api/news`
- Access: `JWT required`
  - [HttpGet]
  - [HttpGet("{id:guid}")]
  - [HttpPost]
  - [HttpPut("{id:guid}")]
  - [HttpDelete("{id:guid}")]

## ParentService — ParentsController
- Base route: `api/parents`
- Access: `JWT required`
  - [HttpGet]
  - [HttpGet("{id}")]
  - [HttpPost]
  - [HttpPut("{id}")]

## ScheduleService — SchedulesController
- Base route: `api/schedules`
- Access: `JWT required`
  - [HttpGet]
  - [HttpGet("admin")]
  - [HttpGet("teacher")]
  - [HttpGet("parent")]
  - [HttpGet("pending")]
  - [HttpGet("{id}")]
  - [HttpPost]
  - [HttpPut("{id}")]
  - [HttpDelete("{id}")]
  - [HttpPut("{id}/approve")]
  - [HttpPut("{id}/reject")]
  - [HttpGet("statistics")]
  - [HttpGet("upcoming")]

## StaffService — AssignmentController
- Base route: `api/[controller]`
- Access: `JWT required`
  - [HttpGet("{id:guid}")]
  - [HttpGet("staff/{staffId:guid}")]
  - [HttpGet("class/{classId:guid}")]
  - [HttpPost]
  - [HttpPut("{id:guid}")]
  - [HttpDelete("{id:guid}")]

## StaffService — PositionController
- Base route: `api/[controller]`
- Access: `JWT required`
  - [HttpGet]
  - [HttpGet("{id:guid}")]
  - [HttpPost]
  - [HttpPut("{id:guid}")]
  - [HttpDelete("{id:guid}")]

## StaffService — StaffController
- Base route: `api/[controller]`
- Access: `JWT required`
  - [HttpGet]
  - [HttpGet("{id:guid}")]
  - [HttpPost]
  - [HttpPut("{id:guid}")]
  - [HttpDelete("{id:guid}")]

## StudentService — StudentsController
- Base route: `api/students`
- Access: `JWT required`
  - [HttpGet]
  - [HttpGet("{id}")]
  - [HttpPost]
  - [HttpPut("{id}")]
  - [HttpGet("{studentId}/parents")]
  - [HttpPost("{studentId}/parents")]
  - [HttpDelete("{studentId}/parents/{parentId}")]
