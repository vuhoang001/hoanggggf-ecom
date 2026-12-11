# Quy trình làm việc với AI (bản chuẩn hóa)

Dành cho người điều khiển agent lập trình. Không phụ thuộc ngôn ngữ hay dự án.
Nguyên tắc nền: **bạn chịu trách nhiệm về kết quả; agent chịu trách nhiệm về sức lao động.**

## 0. Bốn nguyên tắc

1. **Máy kiểm tra, không phải niềm tin.** Mọi "xong" phải có đầu ra lệnh thật. Điều quan trọng thì tự chạy lại.
2. **Việc nhỏ, diff nhỏ.** Một prompt = một thay đổi đọc hiểu được trong 5 phút.
3. **Viết ra, đừng nhớ.** Quyết định nằm trong file (ADR, luật), không nằm trong đầu bạn hay trong cuộc trò chuyện.
4. **Lỗi lặp lại thì thành cơ chế.** Sai hai lần → luật → test hoặc hook.

## 1. Khởi động dự án (làm một lần)

| # | Việc | Bằng chứng xong |
|---|---|---|
| 1 | Viết mục tiêu và **ngoài phạm vi** (ADR-001). Chốt công nghệ, mỗi lựa chọn kèm phương án đã loại | ADR-001 có mục "Out of scope" |
| 2 | `git init`, commit đầu | `git log` có 1 commit |
| 3 | Task runner (`mise`): `build`, `test`, `format`, `docs-check` | Chạy cả bốn, có đầu ra |
| 4 | Khóa phiên bản công cụ | Máy mới chạy `mise install` rồi build được |
| 5 | CI chạy đúng các task trên | PR thử xanh |
| 6 | `AGENTS.md` ≤ 60 dòng: lệnh, cấu trúc, luật, **Never do** | Mỗi dòng truy ngược được về ADR |
| 7 | Một test kiến trúc, đã thấy nó đỏ rồi xanh | Có ảnh/đầu ra cả hai trạng thái |
| 8 | `docs/`: `adrs/TEMPLATE.md`, `architecture.md`, `progress.md` | `docs-check` xanh |

Chưa làm lúc này: hook phức tạp, nhiều subagent, catalog công cụ lớn, sơ đồ nhiều lớp.

## 2. Vòng lặp cho MỌI việc

```
Chọn việc nhỏ → Đóng khung prompt → Kế hoạch (nếu việc lớn) → Test đỏ → Làm → Kiểm chứng → Đọc diff → Rà soát → Commit → Ghi nhớ
```

### 2.1 Mở phiên
```
Read AGENTS.md, docs/adrs and docs/progress.md. Summarize state in 5 lines, list any 
contradiction between them, then wait.
```
Agent nêu sai trạng thái = tài liệu chưa đủ rõ. Sửa tài liệu, đừng sửa prompt.

### 2.2 Đóng khung prompt: Việc + Phạm vi + Mẫu + Bằng chứng
```
<VIỆC>   Add GET /api/v1/books/{id} to Catalog.
<PHẠM VI> Catalog only. One slice under Features/Books/GetBook. No other files.
<MẪU>    Follow the CreateBook slice.
<BẰNG CHỨNG> Test first (show red, then green). Finish with the real output of 
          `mise run build`, `mise run test`, `mise run docs-check`.
```

### 2.3 Việc lớn hoặc chưa rõ: chẩn đoán/kế hoạch trước
```
Do not edit anything. Propose a plan in at most 8 steps, each step independently 
verifiable. Name the files each step touches and the risk. Argue against your own plan 
in 3 lines. Then wait.
```
Bạn duyệt kế hoạch, rồi giao từng bước một.

### 2.4 Test đỏ trước
Bắt agent cho bạn thấy test **đỏ** vì đúng lý do, rồi mới **xanh**. Test chưa từng đỏ có thể là test rỗng.

### 2.5 Kiểm chứng (bạn tự làm)
- Chạy lại `mise run build`, `test`, `docs-check`. Đừng chỉ tin đầu ra agent dán.
- So kết quả với lời agent. Lệch = dừng.

### 2.6 Đọc diff
| Hỏi | Dấu hiệu xấu |
|---|---|
| Có file ngoài phạm vi? | "Nhân tiện sửa luôn" |
| Có thứ tôi không yêu cầu? | Tính năng, abstraction, cấu hình thừa |
| Tôi giải thích được từng thay đổi? | Không → hỏi `Explain this diff line by line` |
| Điều gì sẽ hỏng ở production? | Agent không nêu được → đào sâu |

### 2.7 Rà soát bằng ngữ cảnh sạch
Dùng subagent chỉ-đọc (`arch-reviewer`) hoặc phiên mới để phản biện. Người viết và người rà soát không nên cùng một ngữ cảnh.

### 2.8 Commit và ghi nhớ
- Commit khi xanh, thông điệp theo Conventional Commits.
- Cuối phiên cập nhật `docs/progress.md`: đã xong, đang dở, **prompt kế tiếp**.

## 3. Giao hay tự làm

| Giao cho agent | Tự đọc hoặc tự quyết |
|---|---|
| Boilerplate, CRUD theo mẫu có sẵn | Ranh giới service, mô hình dữ liệu |
| Viết test, cấu hình, migration theo mẫu | Messaging: outbox, idempotency, saga, thứ tự |
| Tài liệu bám theo code | Bảo mật, xác thực, quyền, bí mật |
| Refactor cơ học có test bao quanh | Tiền, dữ liệu cá nhân, xóa dữ liệu |
| Rà soát, tìm lỗi, tra tài liệu thư viện | Chọn công nghệ và đánh đổi (agent chỉ hỏi và ghi lại) |

Việc đầu tiên của mỗi loại (slice mẫu, service mới, mẫu messaging): **bạn đọc từng dòng**. Mọi bản sao sau chép theo nó.

## 4. Quản lý quyết định

1. Có quyết định mới → phỏng vấn tối đa 5 câu, phần còn lại chọn mặc định đơn giản và ghi rõ.
2. Viết ADR theo [TEMPLATE](adrs/TEMPLATE.md): Context, Drivers, Options (có phương án bị loại), Decision, **Compliance Criteria** (mỗi dòng kiểm tra được bằng `grep`, test hoặc CI).
3. Đổi hướng = **ADR mới** thay thế phần cũ. Không sửa ADR đã chấp nhận.
4. Trong **cùng một lượt**: sửa `AGENTS.md`, bảng `docs-sync`, tài liệu liên quan. Một sự thật, một nơi.
5. Tiêu chí máy kiểm tra được → thêm vào `docs-check` hoặc ArchTests.

## 5. Biến lỗi thành cơ chế

```
Agent sai → ghi vào nhật ký lỗi → sai lần 2? →  thêm 1 dòng luật →  máy bắt được? →  test/hook/docs-check
```
Prompt mẫu:
```
You made this mistake twice: <mô tả>. Add the smallest rule that prevents it, one or two 
lines, to AGENTS.md or .agents/rules/. If a machine can catch it, add a test, lint or 
docs-check rule instead and show it failing on a deliberate violation.
```
Thước đo luật tốt: **lần cuối nó chặn được lỗi thật là khi nào?** Không trả lời được thì xóa.

## 6. Quản lý ngữ cảnh

- Phiên ngắn, một mục tiêu. Đổi chủ đề thì mở phiên mới.
- Đầu phiên chỉ đọc ba thứ: `AGENTS.md`, ADR liên quan, `progress.md`.
- Giữ `AGENTS.md` ngắn. Mỗi dòng thừa làm loãng chú ý vào dòng quan trọng.
- Skill và công cụ ngoài: cài từ nguồn tin cậy, **đọc trước khi cài** (chúng có thể chạy lệnh trên máy bạn), ghi nguồn vào `SOURCES.md`.
- Rule trong thư mục tùy chỉnh có thể không tự nạp ở mọi công cụ. Kiểm tra bằng cách hỏi agent mới: `Which rules apply to editing a .cs file, and where did you read them?`

## 7. Dùng nhiều agent

- Song song hóa chỉ việc **độc lập** và **không ghi cùng file**.
- Mẫu tốt: một agent làm, một agent chỉ-đọc rà soát; hoặc nhiều agent đọc/khảo sát cùng lúc, một agent tổng hợp.
- Mỗi agent một phạm vi rõ và một hình thức báo cáo cố định (PASS/FAIL, `file:dòng`, đầu ra lệnh).

## 8. An toàn

- Không đưa bí mật, khóa, dữ liệu thật vào prompt hay repo.
- Việc phá hủy hoặc hướng ra ngoài (xóa, `push --force`, deploy, gửi dữ liệu đi) cần bạn xác nhận. Hook chỉ là lớp phụ; lớp chính là bạn.
- Có điểm quay lại trước việc lớn: commit hoặc nhánh riêng.
- Khi agent từ chối hoặc cảnh báo, hỏi vì sao; đừng đổi cách nói để vượt qua.

## 9. Tín hiệu mất kiểm soát

- Diff lớn hơn ~200 dòng mà bạn chưa đọc.
- Một yêu cầu nhỏ động đến nhiều file.
- Bạn commit chỉ vì "test xanh" mà không biết test kiểm cái gì.
- Tài liệu, luật và code bắt đầu nói khác nhau.
- Bạn không còn giải thích được hệ thống.

Gặp một dấu hiệu: dừng, thu nhỏ bước, dựng lại kế hoạch.

## 10. Nhịp thời gian

| Khi nào | Làm gì |
|---|---|
| Mỗi phiên | Mở phiên (2.1) → vòng lặp → cập nhật `progress.md` |
| Mỗi tính năng | `arch-reviewer`, `docs-check`, commit |
| Mỗi tuần | Đọc nhật ký lỗi; thêm luật/test cho lỗi lặp; xóa luật không còn tác dụng |
| Mỗi mốc | Rà `AGENTS.md` ≤ 60 dòng; ADR còn khớp code không; chạy lại toàn bộ kiểm tra |
| Mỗi dự án xong | Rút bộ khung dùng lại (luật, hook, `docs-check`, ADR mẫu) làm template |

## 11. Đo xem có tiến bộ không

Ghi vào `docs/experiments.md` cho mỗi việc: thời gian, số lần sửa, lỗi lọt qua, bạn có hiểu diff không. So sánh cách làm có và không có luật/mẫu/kế hoạch trên cùng loại việc. Cải tiến quy trình dựa trên số liệu, không dựa trên cảm giác.

## 12. Danh sách kiểm tra một dòng (dán cạnh màn hình)

- [ ] Việc đủ nhỏ? Phạm vi rõ? Có mẫu để theo?
- [ ] Test đã đỏ trước khi xanh?
- [ ] Tôi đã tự chạy lại build, test, docs-check?
- [ ] Tôi đã đọc diff và giải thích được?
- [ ] Có file ngoài phạm vi không?
- [ ] ADR, luật, code còn khớp nhau?
- [ ] Lỗi lặp lại đã thành luật/test chưa?
- [ ] Đã commit và cập nhật `progress.md`?
