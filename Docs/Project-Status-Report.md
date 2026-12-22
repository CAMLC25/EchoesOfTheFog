# Báo cáo hiện trạng đồ án Echoes of the Fog

**Nhóm 15 · Lập trình Game · Unity 6.3 LTS (6000.3.26f1) · Windows 64-bit**

Echoes of the Fog: The Extraction là game hành động sinh tồn 3D góc nhìn thứ ba. Elena, một chuyên viên quân y, tiến vào khu phong tỏa Blackwood để thu mẫu bào tử, tìm em gái và đưa những người sống sót ra khỏi làng. Bản triển khai gồm hai màn nối tiếp nhau và kết thúc bằng cuộc thoát hiểm bằng xe Scout Car.

## Luồng chơi và điều kiện hoàn thành

| Chặng | Triển khai hiện tại |
|---|---|
| Bìa rừng Blackwood | Elena có thể đấm trước khi nhặt súng. Mười Runner xuất hiện dọc tuyến rừng. Một Runner được chọn ngẫu nhiên để đánh rơi mẫu bào tử khi chết. Elena phải hạ đủ 10 Runner, nhặt mẫu và tới cổng làng. |
| Làng Blackwood | Elena nhấn F để sửa máy phát điện. Sau khi động tác sửa hoàn tất, điện và cổng cách ly được khôi phục. Elena qua cầu, cứu ba người trong trạm y tế rồi bảo vệ họ trên đường tới Scout Car. |
| Kết thúc | Khi cả nhóm lên xe, người chơi lái qua cổng Blackwood ban đầu. Game cập nhật mốc hoàn thành và hiển thị màn kết thúc. Elena chết hoặc NPC đang được hộ tống tử vong sẽ dẫn tới Game Over. |

So với bản mô tả ban đầu, cảnh hộ tống và thoát hiểm được đưa vào cuối màn Làng. Việc sửa điện điều khiển cổng cách ly. Điều kiện thắng là đưa đủ ba người lên xe và lái qua cổng, thay cho cơ chế phòng thủ xe theo bộ đếm 45 giây. Trạm y tế là nơi tìm và giải cứu ba NPC.

## Triển khai kỹ thuật

- **Nhân vật và chiến đấu.** Elena dùng Rigidbody, Capsule Collider, camera Cinemachine và Animator. Người chơi có thể đi, chạy, nhảy, đấm, rút hoặc cất súng, bắn và nạp đạn. Hộp cứu thương kích hoạt động tác băng bó ba giây và hồi tối đa 40 máu.
- **AI và hộ tống.** Runner và Tanker dùng máy trạng thái hữu hạn bằng C# và NavMeshAgent. NPC chuyển sang đi theo sau khi được cứu. Animation chết của NPC diễn ra trước khi hiện Game Over.
- **Giao diện và âm thanh.** Game có menu chính, hướng dẫn, giới thiệu, HUD nhiệm vụ, màn tải, tạm dừng, chơi lại và màn kết thúc. Mỗi màn có nhạc riêng. Menu âm thanh lưu năm mức âm lượng bằng PlayerPrefs.
- **Dữ liệu.** `campaign.json` lưu mốc chiến dịch và trạng thái khi vào Làng, gồm máu, đạn, hộp cứu thương, trạng thái súng và mẫu bào tử. `Assets/StreamingAssets/GameConfig.csv` chứa cấu hình quái được phát hành cùng game.
- **Tổ chức dự án.** Các scene phát hành nằm trong `Assets/Game/Scenes/Main`. Scene thử, bộ kiểm thử EditMode/PlayMode và công cụ Editor có thư mục riêng. Tài nguyên bên thứ ba dùng cho dự án được tổ chức trong `Assets/Game/ThirdParty`.

## Kiểm thử và bàn giao

| Phạm vi | Kết quả đã ghi nhận |
|---|---|
| Toàn bộ bộ test sau đợt tổ chức asset | 23/23 EditMode và 66/66 PlayMode. |
| Cập nhật menu chính | 3/3 test cho rê chuột, bàn phím và bảng âm thanh. |
| Cập nhật băng bó cho Elena | 7/7 test cho nhóm hồi máu, vật phẩm và qua cầu sau khi sửa điện. |
| Hiệu năng đoạn hộ tống | Nhóm đánh giá đạt sau khi chơi thử. Báo cáo chưa có số liệu FPS hoặc frame time trên máy demo. |

Bản bàn giao Windows dùng ba scene theo thứ tự `MainMenu`, `Level01_Forest`, `Level02_Village`. Khi trình diễn, có thể kiểm tra mốc lưu bằng cách thoát sau khi hoàn thành màn Rừng, mở lại game và chọn **Tiếp tục**. Bản build phân phối dưới dạng ZIP chứa toàn bộ thư mục đầu ra của Unity. Xem [hướng dẫn tải dự án và build Windows](../README.md#tải-và-mở-project).
