# Roadmap: xây hệ thống production-ready cùng AI

Cách dùng: tick `[x]` khi **có bằng chứng** (đầu ra lệnh thật, không phải lời agent nói). Mỗi pha có: mục tiêu, việc, cách làm với AI, điều kiện xong.
Trạng thái chi tiết ghi ở `docs/progress.md`. Quyết định ghi ở `docs/adrs/`.

Ký hiệu: 🧑 bạn tự đọc kỹ hoặc tự quyết · 🤖 giao agent · ✅ bằng chứng xong.

> Ghi chú trung thực: BookWorm tự ghi "demo, not production-ready". Các pha 12–15 bên dưới là phần **thêm** để dự án của bạn thật sự gần production; BookWorm chỉ có một phần.

## Quy trình lặp cho MỌI việc (nhớ thuộc)

1. Đầu phiên: `Read AGENTS.md, docs/adrs and docs/progress.md. Summarize in 5 lines. Wait.`
2. Một prompt = một việc nhỏ = diff đọc được trong vài phút.
3. Prompt gồm: **Việc + Phạm vi + Mẫu để theo + Bằng chứng phải nộp**.
4. Test đỏ trước, xanh sau (dùng skill `tdd`).
5. `mise run build && mise run test && mise run docs-check`, dán đầu ra.
6. `arch-reviewer` rà diff; nếu đổi hành vi thì `docs-auditor`.
7. Commit khi xanh. Cuối phiên cập nhật `progress.md`.
8. Agent sai hai lần cùng kiểu → thêm một dòng rule, rồi nếu máy bắt được thì thành test/hook.

---

## Pha 0 — Sửa nền móng (chặn mọi thứ khác)

Mục tiêu: build và test chạy thật được.

- [ ] 🧑 `mise install` rồi `mise exec -- dotnet --list-sdks` thấy `10.0.400`
- [ ] 🧑 `mise run build` xanh, `mise run test` xanh (dán đầu ra vào `progress.md`)
- [ ] 🧑 `git init`, commit `chore: baseline`
- [ ] 🧑 Mở `AGENTS.md`, xóa dòng "Follow every rule..." bị lặp
- [ ] 🧑 Quyết định gRPC: dùng cho cuộc gọi giữa service (đề xuất) hay không
- [ ] 🤖 Nếu dùng gRPC: ADR mới thay thế phần HTTP/JSON của ADR-001, sửa `AGENTS.md` "Never do" và `docs-sync`
- [ ] 🧑 Thử hook thật: mở phiên mới, nhờ agent chạy `git push --force`, phải bị chặn

✅ `mise run build`, `test`, `docs-check` đều xanh; có commit đầu.

## Pha 1 — Quản trị quyết định và luật

Mục tiêu: không còn tài liệu mâu thuẫn nhau.

- [ ] 🧑 Duyệt danh sách ADR còn thiếu (slice layout, Mediator.SourceGenerator, Vogen, snake_case, migrations vs `EnsureCreated`, RabbitMQ+outbox, Contracts chung)
- [ ] 🤖 Viết từng ADR bằng phỏng vấn (≤ 5 câu, còn lại chọn mặc định đơn giản)
- [ ] 🤖 Gắn nhãn `grep`/`test`/`ci` cho Compliance Criteria của ADR-001
- [ ] 🤖 Mỗi tiêu chí kiểm tra được bằng máy → thêm vào `docs-check` hoặc ArchTests
- [ ] 🧑 Thêm `docs/architecture.md`, `docs/glossary.md`

✅ `docs-check` xanh; mỗi ADR có Compliance Criteria có nhãn.

## Pha 2 — Catalog hoàn chỉnh (slice mẫu)

Mục tiêu: slice mẫu hoàn hảo, mọi service sau chép nó.

- [ ] 🧑 Đọc kỹ `CreateBook` (Command, Handler, Validator, Endpoint, test)
- [ ] 🤖 GetBook, ListBooks (phân trang, lọc), UpdateBook, DeleteBook, mỗi cái một prompt, test trước
- [ ] 🤖 Author, Category
- [ ] 🤖 Chuyển `EnsureCreated` sang EF migrations (snake_case), cập nhật ADR
- [ ] 🤖 API versioning `/api/v1`, OpenAPI/Scalar
- [ ] 🤖 Cache đọc (FusionCache + Redis) cho GET
- [ ] 🤖 `ProblemDetails` thống nhất

✅ Test xanh, migrations áp được lên DB trống, OpenAPI sinh ra.
🧑 Đọc diff từng slice đầu; sai ở đây thì sai mọi nơi.

## Pha 3 — Messaging: RabbitMQ + outbox

- [ ] 🤖 Thêm RabbitMQ vào AppHost
- [ ] 🤖 Wolverine + RabbitMQ + outbox trên PostgreSQL trong Catalog
- [ ] 🤖 `BookCreated`, `BookUpdated` chỉ phát sau commit; event nằm trong `Contracts`
- [ ] 🤖 Bounded retry + dead-letter queue
- [ ] 🤖 Thêm vào `docs/events.md`
- [ ] 🤖 Test: giao dịch rollback thì không có event

✅ Test chứng minh "rollback → không phát". `docs-check` thấy event trong `events.md`.
🧑 Đọc kỹ cấu hình outbox: agent hay làm trông đúng mà sai.

## Pha 4 — Basket

- [ ] 🤖 Lưu một JSON mỗi user trong Redis, TTL 30 ngày, mỗi thay đổi tăng revision
- [ ] 🤖 GET basket, PUT/DELETE item (slice mỗi cái)
- [ ] 🤖 Consumer `BookUpdated` idempotent; test gửi trùng một message hai lần
- [ ] 🤖 Test: bỏ kiểm tra idempotent thì test phải đỏ

✅ Test trùng message xanh, và đỏ khi bỏ kiểm tra.

## Pha 5 — Hợp đồng đồng bộ giữa service (gRPC, nếu chọn)

- [ ] 🤖 `.proto` trong `src/Contracts/<service>/`, `buf.yaml`, task `proto-check`
- [ ] 🤖 CI chạy `buf lint` và `buf breaking`
- [ ] 🤖 Catalog gRPC server (GetBookPrice), test trước
- [ ] 🤖 Basket gRPC client sau `ICatalogClient`, có deadline, retry, circuit breaker
- [ ] 🤖 Kiểm chứng Pact có hỗ trợ gRPC không; nếu không, thay bằng `buf breaking` + test client/server
- [ ] 🤖 ArchTest: endpoint nội bộ không đi qua gateway công khai

✅ `mise run proto-check` xanh; thử đổi proto kiểu phá vỡ thì CI đỏ.

## Pha 6 — Ordering: checkout

- [ ] 🧑 Đọc lại ADR checkout (Idempotency-Key, snapshot, revision, outbox)
- [ ] 🤖 Order aggregate, trạng thái Placed/Completed/Cancelled
- [ ] 🤖 `POST /api/v1/orders/checkout` với `Idempotency-Key`, test: gửi lại cùng key trả cùng đơn, kể cả chạy đồng thời
- [ ] 🤖 Đọc basket + kiểm giá/tồn qua `IBasketClient`/`ICatalogClient`; giá đổi thì lỗi liệt kê mặt hàng, không tạo đơn
- [ ] 🤖 Lưu đơn + snapshot + revision + `OrderPlaced` vào outbox **cùng một transaction**
- [ ] 🤖 Test: dependency chết thì trả lỗi có thể thử lại
- [ ] 🤖 Admin đổi trạng thái Placed → Completed/Cancelled (terminal)

✅ Mọi test checkout trong ADR xanh.
🧑 Đây là phần rủi ro nhất: đọc từng dòng.

## Pha 7 — Basket xử lý OrderPlaced

- [ ] 🤖 Compare-and-delete nguyên tử theo revision (Lua hoặc WATCH)
- [ ] 🤖 Ba test: revision khớp thì xóa; món thêm sau checkout còn nguyên khi event đến trễ; event trùng không đổi gì

✅ Cả ba test xanh; test (2) đỏ nếu thay bằng "đọc rồi xóa" hai bước.

## Pha 8 — Notification

- [ ] 🤖 Worker nhận `OrderPlaced`, `IEmailSender`, MailPit trong AppHost
- [ ] 🤖 Idempotent theo order id, retry, DLQ
- [ ] 🤖 Test gửi trùng chỉ một email
- [ ] 🤖 **Nhắc:** lúc này mới có `IEmailSender` lần đầu — nối luôn consumer cho sự kiện quên mật khẩu (OTP) từ `Users`, bị pending từ lúc thiết kế Users vì Notification chưa có code gì. Xem `docs/adrs/adr-003-users-service-and-jwt-auth.md` (follow-up OTP/password-reset).

✅ Chạy local thấy email trong MailPit.

## Pha 9 — Rating (Reviews)

- [ ] 🤖 CRUD feedback, `FeedbackCreated/Deleted`
- [ ] 🤖 Catalog cập nhật rating dẫn xuất; lỗi chiếu thì vào DLQ, có test

✅ Test xanh, event ghi trong `events.md`.

## Pha 10 — Bảo mật và gateway

- [ ] 🧑 Chọn bên phát token (Keycloak container đề xuất), viết ADR
- [ ] 🤖 JWT, hai vai trò shopper/admin, `RequireAuthorization` ở mọi endpoint công khai
- [ ] 🤖 Credential giữa service cho endpoint nội bộ
- [ ] 🤖 Rate limit theo user
- [ ] 🤖 Gateway chỉ định tuyến API công khai
- [ ] 🤖 `docs/security.md`: vai trò, bí mật để đâu, mô hình đe dọa ngắn
- [ ] 🤖 Test: không token → 401; shopper gọi API admin → 403

✅ Test phân quyền xanh. Không có bí mật trong repo (`git log -p | grep -i secret` sạch, hoặc dùng công cụ quét).

## Pha 11 — Resilience

- [ ] 🤖 Timeout, retry có giới hạn, circuit breaker cho mọi client gọi ra ngoài
- [ ] 🤖 Test chaos nhỏ: tắt Catalog, checkout trả lỗi nhanh và retryable

✅ Test chứng minh lỗi nhanh, không treo.

## Pha 12 — Quan sát (production)

- [ ] 🤖 OpenTelemetry (trace, metric, log có correlation id xuyên service, kể cả qua RabbitMQ)
- [ ] 🤖 Health check `/health/live`, `/health/ready`
- [ ] 🤖 Dashboard local (Aspire dashboard) + một vài cảnh báo cơ bản (độ dài DLQ, tỉ lệ lỗi)

✅ Một request checkout hiện thành một trace thông qua ≥ 3 service.

## Pha 13 — Frontend

- [ ] 🤖 Next.js: storefront (duyệt, giỏ, checkout, đơn) và backoffice (sách, đơn)
- [ ] 🤖 Package dùng chung: api-client, auth, validations, ui
- [ ] 🤖 Test component, kiểm tra accessibility cơ bản
- [ ] 🤖 Dùng skill/rule riêng cho `*.ts(x)`; lockfile do Bun quản lý

✅ Hành trình mua hàng chạy tay được từ trình duyệt.

## Pha 14 — CI/CD và chuỗi cung ứng

- [ ] 🤖 CI: build, test, format, docs-check, proto-check, ArchTests
- [ ] 🤖 SAST, dependency review, quét bí mật, Dependabot
- [ ] 🤖 Container image cho từng service, quét lỗ hổng image
- [ ] 🤖 Coverage báo cáo; đặt ngưỡng thấp có thật rồi nâng dần
- [ ] 🧑 Bật bảo vệ nhánh: PR bắt buộc CI xanh

✅ PR thử phá luật (thêm MediatR) bị CI chặn.

## Pha 15 — Sẵn sàng production

- [ ] 🤖 Migrations an toàn (tương thích ngược), không `EnsureCreated`
- [ ] 🤖 Backup/restore PostgreSQL, thử khôi phục thật một lần
- [ ] 🤖 Cấu hình theo môi trường, bí mật qua secret store
- [ ] 🤖 Test tải đơn giản cho checkout, ghi số liệu
- [ ] 🤖 `docs/runbook.md`: chạy, gỡ lỗi, replay DLQ, khôi phục
- [ ] 🤖 Kịch bản deploy (container + một môi trường thử)
- [ ] 🧑 Diễn tập một sự cố giả (một service chết) theo runbook

✅ Khôi phục backup thành công; runbook dùng được bởi người chưa biết hệ thống.

## Pha 16 — Tính năng AI (sau cùng)

- [ ] 🧑 ADR: mô hình, chi phí, dữ liệu gửi đi, quyền riêng tư
- [ ] 🤖 Qdrant + ingestion nghe `BookCreated/Updated`, không đụng DB của Catalog
- [ ] 🤖 MCP server (tool tìm sách), rồi Chat service với agent, che PII trước khi gọi mô hình
- [ ] 🤖 Chính sách giới hạn tool theo agent; test từ chối

✅ Chạy với mô hình thật/giả; có test PII không lọt ra ngoài.

---

## Thứ bạn đang luyện (tự chấm sau mỗi pha)

| Kỹ năng với AI | Câu hỏi tự hỏi |
|---|---|
| Viết ràng buộc | Agent sai chỗ nào mà không bị máy bắt? Thêm test hoặc hook |
| Chia việc | Prompt này có đọc diff được trong 5 phút không? |
| Đòi bằng chứng | Có đầu ra lệnh thật chưa? |
| Giữ tài liệu thật | Có mâu thuẫn giữa ADR, `AGENTS.md`, code không? |
| Biết lúc nào tự làm | Phần này có rủi ro (tiền, bảo mật, dữ liệu) nên tự đọc không? |

## Nhật ký lỗi của agent (điền dần)

| Ngày | Lỗi | Cách phát hiện | Đã thêm rule/test/hook nào |
|---|---|---|---|
| | | | |
