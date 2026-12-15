# ADR-001 — Phạm vi và stack của hoanggggf-ecom

> **Decision:** Dựng MVP book shop gồm năm dịch vụ .NET (Catalog, Basket, Ordering, Rating, Notification) trên Aspire, mỗi dịch vụ sở hữu kho dữ liệu riêng, messaging bất đồng bộ qua Wolverine + RabbitMQ với transactional outbox.
> **Why:** Chạy trọn hành trình mua sách trên local bằng một lệnh, đồng thời luyện thiết kế ranh giới dịch vụ và các mẫu xử lý thông điệp.
> **Rejected:** Modular monolith — loại vì không luyện được ranh giới dịch vụ và xử lý lỗi phân tán.
> **Impact:** Mỗi dịch vụ là một tiến trình và một kho dữ liệu; chỉ chia sẻ qua BuildingBlocks và sự kiện; không dịch vụ nào đọc trực tiếp cơ sở dữ liệu của dịch vụ khác.

size: long: ADR-001 ghi trọn phạm vi MVP, quyền sở hữu dữ liệu, luồng checkout và các mặc định tạm thời — cố ý dài.

- **Trạng thái** — Accepted cho các quyết định đã chốt. Các mặc định tạm thời được ghi ở cuối. Superseded in part by ADR-002 (giao thức đồng bộ giữa các dịch vụ và ngoại lệ gRPC) và by ADR-003 (xác thực/JWT, quyền quản trị Catalog); phần còn lại của ADR này vẫn hiệu lực.
- **Ngày** — 2026-12-11

## Mục tiêu và phạm vi MVP

Chạy trọn hành trình mua sách trên máy local bằng một lệnh: duyệt danh mục → thêm vào giỏ → checkout → đặt đơn → nhận email xác nhận. MVP cũng dùng để thực hành thiết kế ranh giới dịch vụ và các mẫu xử lý thông điệp.

Trong phạm vi gồm Catalog, Basket, Ordering, Rating (ngữ cảnh Reviews), Notification, xác thực JWT đơn giản và backoffice quản trị sách, đơn hàng.

Ngoài phạm vi gồm thanh toán thật, giữ chỗ tồn kho, AI chat và các tính năng AI khác, tìm kiếm vector, MCP, che thông tin định danh cá nhân (PII redaction) và triển khai cloud. Stub thanh toán luôn thành công. Ranh giới dịch vụ và hợp đồng phiên bản hóa cho phép bổ sung tích hợp AI, tìm kiếm vector và hạ tầng cloud về sau.

## Dịch vụ và quyền sở hữu dữ liệu

| Thành phần | Trách nhiệm và lưu trữ |
| --- | --- |
| Catalog | Dịch vụ .NET quản lý danh mục sách, giá và khả năng cung ứng. Sở hữu một cơ sở dữ liệu PostgreSQL riêng, truy cập bằng EF Core. |
| Basket | Dịch vụ .NET sở hữu giỏ hàng trong Redis. Redis là kho dữ liệu duy nhất của Basket. |
| Ordering | Dịch vụ .NET sở hữu checkout, đơn hàng và trạng thái đơn. Sở hữu một cơ sở dữ liệu PostgreSQL riêng, truy cập bằng EF Core. |
| Rating | Dịch vụ .NET cho ngữ cảnh Reviews. Sở hữu một cơ sở dữ liệu PostgreSQL riêng, truy cập bằng EF Core. |
| Notification | Worker .NET riêng, nhận sự kiện đặt hàng qua RabbitMQ và gửi email xác nhận. |
| Next.js | Giao diện mua sách và backoffice. |

Aspire khởi động toàn bộ dịch vụ, worker, Next.js và các phụ thuộc local bằng một lệnh. Dùng WolverineFx với RabbitMQ cho các sự kiện ghi nhận sự việc đã xảy ra. Bên phát sự kiện dùng transactional outbox khi phát sinh sự kiện cùng một thay đổi dữ liệu bền vững. Consumer xử lý idempotent. Chỉ chia sẻ thư viện BuildingBlocks nhỏ cho cấu hình mặc định của dịch vụ, thiết lập messaging và kiểu nền tảng. Mỗi dịch vụ sở hữu kho dữ liệu và mã nghiệp vụ của mình.

**Phương án loại bỏ — Modular monolith.** Các tiến trình riêng làm tăng chi phí vận hành local và xử lý lỗi phân tán, đồng thời phục vụ mục tiêu thực hành ranh giới dịch vụ và messaging.

## Redis là kho dữ liệu duy nhất của Basket

Mỗi người dùng có một giỏ được lưu bằng một Redis hash hoặc tài liệu JSON kèm TTL. Mỗi thay đổi giỏ tăng revision. Checkout đọc nội dung và revision cùng nhau, rồi Ordering lưu revision vào đơn. Sau khi đặt đơn, dữ liệu mua hàng chính thức nằm trong Ordering.

Basket xử lý `OrderPlaced` bằng thao tác compare-and-delete nguyên tử trong Redis. Nếu revision hiện tại bằng revision trong sự kiện, xóa giỏ. Nếu khác, giữ giỏ và ghi log mức info. Nếu giỏ đã biến mất, xử lý thành công mà không thay đổi dữ liệu. Có thể dùng Lua hoặc giao dịch Redis với WATCH. Revision phải phân biệt được các lần tạo lại giỏ để một sự kiện cũ không xóa nhầm giỏ mới.

**Phương án loại bỏ — PostgreSQL và Redis cache.** Dữ liệu giỏ tồn tại ngắn hạn và không cần truy vấn quan hệ. Một kho dữ liệu giảm chi phí vận hành và đồng bộ cache.

## Checkout không dùng saga trong MVP

1. Checkout nhận header `Idempotency-Key`. Ordering bảo đảm gửi lại cùng khóa trả về đơn đã tạo, kể cả khi các yêu cầu chạy đồng thời. Việc lưu khóa và đơn diễn ra trong cùng giao dịch.
2. Ordering đọc Basket và truy vấn Catalog qua HTTP/JSON để xác minh giá và khả năng cung ứng. Nếu thông tin thay đổi kể từ lúc lập giỏ, trả lỗi liệt kê các mặt hàng thay đổi và không tạo đơn. Cả hai cuộc gọi dùng timeout, retry có giới hạn và circuit breaker. Khi một dịch vụ phụ thuộc không khả dụng, checkout trả nhanh lỗi có thể thử lại.
3. Stub thanh toán luôn thành công. Ordering lưu đơn ở trạng thái `Placed`, kèm ảnh chụp dữ liệu mặt hàng đã mua và revision giỏ. Cùng giao dịch PostgreSQL đó, Ordering ghi `OrderPlaced` vào outbox. Sự kiện chứa mã đơn và revision giỏ đã checkout cùng thông tin định danh giỏ cần cho việc xóa.
4. Basket nhận `OrderPlaced` để xóa giỏ theo revision. Consumer xử lý idempotent và được retry khi lỗi. Lỗi xóa giỏ không ảnh hưởng đến đơn đã đặt.
5. Notification nhận `OrderPlaced` để gửi email xác nhận, xử lý idempotent theo mã đơn.
6. Chỉ admin được chuyển đơn từ `Placed` sang `Completed` hoặc `Cancelled`. Hai trạng thái đích đều là trạng thái cuối.

**Phương án loại bỏ — Saga có bước bù trừ.** Checkout MVP chỉ ghi nhận đơn trong Ordering và phát sự kiện cho các xử lý sau đặt hàng. Xem lại khi tích hợp thanh toán thật hoặc giữ chỗ tồn kho.

## HTTP/JSON là giao thức đồng bộ mặc định của MVP

Next.js gọi backend bằng HTTP/JSON. Ordering cũng dùng HTTP/JSON khi gọi Basket và Catalog. Mỗi dịch vụ đặt endpoint nội bộ dưới `/internal/v1`, yêu cầu credential giữa các dịch vụ và loại các endpoint này khỏi định tuyến của gateway công khai. Tài liệu OpenAPI là hợp đồng của endpoint phiên bản `v1`.

Ordering gọi các dịch vụ qua interface có kiểu `IBasketClient` và `ICatalogClient` trong thư mục `Infrastructure` của Ordering. Các client áp dụng timeout, retry và circuit breaker. Dùng Pact cho kiểm thử hợp đồng do Ordering làm consumer đối với cả hai cuộc gọi.

**Quyết định ban đầu — HTTP/JSON cho các cuộc gọi đồng bộ.** Quyết định này được bổ sung ngoại lệ cho truy vấn giá của Basket sang Catalog. Các cuộc gọi của Ordering tiếp tục theo hợp đồng HTTP/JSON ở trên.

### Ngoại lệ gRPC cho truy vấn giá của Basket

Basket gọi `catalog.v1.BookPrices/GetPrice` bằng hợp đồng Protobuf trong `src/Contracts`, qua endpoint HTTP/2 riêng với credential giữa hai dịch vụ. Catalog sở hữu giá và revision của sách. Basket lưu giá tại lúc ghi mặt hàng vào Redis. Các DTO sự kiện chia sẻ nằm trong `src/Contracts/IntegrationEvents/Events`. Thư mục Contracts chỉ chứa hợp đồng truyền dữ liệu.

Catalog ghi `BookCreated` và `BookUpdated` vào outbox PostgreSQL trong cùng giao dịch với dữ liệu sách. Wolverine chuyển tiếp sự kiện đã commit đến RabbitMQ. Basket giữ giá mới nhất từ `BookUpdated` trong Redis theo mã sách và chỉ áp dụng revision tăng dần bằng thao tác nguyên tử. Giá ban đầu trong giỏ được giữ để hỗ trợ kiểm tra thay đổi lúc checkout. Các route giỏ hiện chỉ bật trong môi trường Development trong khi quyền sở hữu giỏ qua JWT chưa được triển khai.

## Compliance Criteria

- Một lệnh Aspire dựng toàn bộ hệ thống local. Kiểm thử end-to-end chạy từ duyệt sách đến nhận email xác nhận.
- Mỗi dịch vụ và Notification worker đều có kiểm thử. Pact xác minh cả hợp đồng Ordering–Basket và Ordering–Catalog.
- Kiểm thử checkout xác minh gửi lại cùng khóa trả về cùng đơn, thay đổi giá hoặc khả năng cung ứng trả danh sách mặt hàng thay đổi mà không tạo đơn, và dịch vụ phụ thuộc không khả dụng trả lỗi có thể thử lại.
- Kiểm thử consumer của Basket xác minh revision khớp thì xóa giỏ, mặt hàng thêm sau checkout vẫn còn khi sự kiện đến trễ, và sự kiện trùng không thay đổi dữ liệu.

## Open questions / deferred

- **Giỏ hàng — default, revisit later.** Một tài liệu JSON cho mỗi người dùng đã đăng nhập, TTL 30 ngày kể từ lần sửa gần nhất, và Lua cho compare-and-delete.
- **Xác thực và định tuyến — default, revisit later.** Một bên phát JWT nội bộ, hai vai trò shopper và admin, một gateway local định tuyến các API công khai, và credential cấu hình riêng cho từng dịch vụ gọi API nội bộ.
- **Idempotency của checkout — default, revisit later.** Khóa có phạm vi theo người dùng và được lưu cùng đơn.
- **Email local — default, revisit later.** Dùng hộp thư SMTP local để nhận và kiểm tra email. Notification sở hữu trạng thái gửi bền vững theo mã đơn. Cơ chế chống gửi trùng khi tiến trình dừng giữa lúc SMTP nhận thư và lúc lưu trạng thái thuộc thiết kế tích hợp email.
- **Chi tiết triển khai — default, revisit later.** Dùng một tiến trình PostgreSQL local với cơ sở dữ liệu riêng cho từng dịch vụ sở hữu PostgreSQL. Giữ cấu hình timeout, retry và circuit breaker theo từng client. Phiên bản thư viện, schema dữ liệu và quy tắc nghiệp vụ chi tiết sẽ được chốt khi triển khai.
