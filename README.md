# Chụp Hướng Dẫn

Công cụ chụp màn hình và đánh dấu ảnh để làm tài liệu hướng dẫn. Dành cho Windows 10/11, không cần cài đặt.

**[Tải ChupHuongDan.exe](https://github.com/dvdung90-svg/chup-huong-dan/releases/latest/download/ChupHuongDan.exe)**, đặt vào một thư mục riêng rồi mở. Công cụ ghi `settings.ini` cạnh file exe.

File chưa có chữ ký số nên Windows có thể hiện cảnh báo SmartScreen ở lần mở đầu. Nếu muốn tự kiểm chứng, tải mã nguồn về và chạy `build.bat` để tự tạo file exe bằng trình biên dịch có sẵn trong Windows.

## Chụp

| Phím | Việc |
|---|---|
| Ctrl+Alt+1 | Kéo chọn một vùng, hoặc bấm vào một cửa sổ để chụp đúng cửa sổ đó |
| Ctrl+Alt+2 | Chụp cả màn hình đang có con trỏ |
| Ctrl+Alt+3 | Chụp lại đúng vùng vừa rồi (các ảnh trong bài sẽ bằng cỡ nhau) |

Khi đang chọn vùng: phím mũi tên dịch con trỏ từng điểm ảnh, Esc hoặc chuột phải để huỷ.

## Đổi phím tắt

Các phím trong tài liệu này là mặc định. Bấm "Phím tắt" ở cửa sổ chính (hoặc "Đổi phím tắt…" trong menu ở khay hệ thống), bấm vào ô rồi gõ phím muốn dùng.

- Phím chụp cần kèm Ctrl+Alt, Ctrl+Shift hoặc Alt; phím F1–F24 và PrtSc dùng riêng cũng được.
- Phím chọn công cụ là một chữ cái hoặc chữ số.
- Backspace để bỏ trống. Phím trùng nhau hoặc đang bị ứng dụng khác chiếm sẽ được báo đỏ.
- Nếu PrtSc bị báo đang dùng: vào Settings của Windows > Accessibility > Keyboard, tắt mục dùng phím Print screen để mở chụp màn hình.

## Đánh dấu

| Phím | Công cụ | Phím | Công cụ |
|---|---|---|---|
| V | Chọn, di chuyển, sửa | T | Chữ |
| R | Khung vuông | H | Tô sáng |
| O | Hình tròn | B | Che mờ thông tin |
| N | Số thứ tự, tự tăng | S | Làm nổi một vùng, phần còn lại tối đi |
| A | Mũi tên | C | Cắt ảnh |
| L | Đường kẻ | | |

- Giữ Shift khi vẽ để được hình vuông, hình tròn đều hoặc đường thẳng góc 45°.
- Bật "Kèm số thứ tự" để mỗi khung vẽ ra có sẵn số.
- Bảng bên phải chỉ hiện tuỳ chọn của công cụ đang cầm hoặc đánh dấu đang chọn. Kiểu đó được nhớ cho lần vẽ sau.
- Với công cụ Chọn: bấm đúp vào chữ để sửa chữ, bấm đúp vào số để đổi số.
- Delete xoá, Ctrl+D nhân đôi, mũi tên dịch 1 điểm (kèm Shift: 10 điểm), Ctrl+Z / Ctrl+Y hoàn tác / làm lại.
- Ctrl + lăn chuột để phóng to, giữ nút giữa để kéo ảnh.

## Xuất ảnh

- Ctrl+C sao chép để dán vào Word, Google Docs.
- Ctrl+S lưu nhanh vào `Pictures\ChupHuongDan`, Ctrl+Shift+S chọn tên và nơi lưu (PNG hoặc JPG).
- Thẻ "Viền ảnh" ở bảng bên phải có sẵn mẫu xem trước, thêm viền, bo góc, bóng, nền đệm. Thiết lập này giữ nguyên cho các ảnh sau.

## Lưu ý

- Che mờ không bảo mật tuyệt đối. Với mật khẩu, số thẻ, hãy dùng khung vuông tô nền Đặc.
- Cài đặt nằm trong `settings.ini` cạnh file exe. Xoá file này để về mặc định.
- Sửa mã trong `src` rồi chạy `build.bat` để biên dịch lại.
