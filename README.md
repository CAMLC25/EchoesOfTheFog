# Echoes of the Fog: The Extraction

**Tiếng Vọng Trong Sương: Cuộc Giải Cứu** — đồ án game 3D Unity của **Nhóm 15**, học phần Lập trình Game.

Game hành động sinh tồn góc nhìn thứ ba, lấy bối cảnh ngôi làng Blackwood bị cô lập sau một đợt bùng phát bào tử nấm độc. Người chơi vào vai **Elena**, một chuyên viên quân y tiến vào vùng dịch để tìm mẫu dịch chiết bào tử, giải cứu em gái và những người sống sót, rồi tìm đường thoát bằng xe tải.

![Hình nền menu Echoes of the Fog](Assets/Game/UI/Backgrounds/Background.png)

> **Trạng thái:** chiến dịch hai màn chơi được từ menu chính đến kết thúc. Cuộc hộ tống và lái xe thoát hiểm diễn ra cuối màn Làng Blackwood.

## Tính năng hiện có

- Elena có camera third-person xử lý vật cản, chiến đấu tay không, rút/cất súng, sửa máy phát điện và băng bó.
- Súng **Gun_31** dùng hitscan và hỗ trợ bắn thường, ngắm bắn, nạp đạn và quản lý đạn dự trữ.
- **Runner và Tanker** dùng C# FSM và NavMeshAgent. Quái tuần tra, phát hiện người chơi, truy đuổi và tấn công.
- Menu chính, hướng dẫn, giới thiệu cốt truyện, HUD, màn tải, tạm dừng, Game Over và màn kết thúc.
- Nhạc nền theo màn, hiệu ứng âm thanh và năm thanh âm lượng có thể chỉnh riêng.
- Môi trường Flooded Grounds, ánh sáng/fog, collider và NavMesh riêng cho từng màn.

## Hai màn chơi

| Màn | Nội dung hiện tại | Cách đi tiếp |
|---|---|---|
| **Level01_Forest** — Bìa rừng | Tìm súng dọc đường, hạ 10 Runner xuất hiện theo tuyến từ rừng đến cổng và nhặt mẫu bào tử rơi từ một Runner được chọn ngẫu nhiên. Bàn ở cổng có một hộp đạn và một hộp cứu thương. | Sau khi hạ đủ 10 Runner và thu mẫu, đến cổng rồi chọn **Vào làng**. |
| **Level02_Village** — Làng Blackwood | Sửa máy phát điện để mở cổng cách ly, qua cầu và giải cứu ba người tại trạm y tế. Hộ tống họ đến Scout Car trong khi đối phó Runner và Tanker. | Đưa đủ ba người đến xe, nhấn **F** để lên xe rồi lái qua cổng Blackwood ban đầu. |

Ở màn Làng, đến gần máy phát điện và **nhấn F một lần**. Động tác sửa chạy đến hết, sau đó đèn và cổng cách ly được cấp điện. Qua cầu tới nhà có dấu thập đỏ và nhấn **F** với từng người để họ đi theo. Giải cứu cả nhóm cũng giúp Elena lấy chìa khóa xe. Trong trạm có hai hộp đạn và hai hộp cứu thương. Khi lái xe, dùng **chuột** để quan sát, **W/S** để tiến hoặc lùi và **A/D** để đánh lái. Rơi xuống kênh hoặc để một người đang được hộ tống tử vong sẽ dẫn tới Game Over.

Khi hoàn thành màn Rừng, game lưu máu, đạn, hộp cứu thương, trạng thái súng và mẫu bào tử vào `campaign.json` trong `Application.persistentDataPath`. **Tiếp tục** và **Chơi lại màn Làng** khôi phục mốc đầu màn Làng. Khi thoát khỏi Blackwood, game cập nhật trạng thái hoàn thành trong cùng tệp. **ĐẶT LẠI GAME** trong Hướng dẫn xóa mốc chiến dịch. Các mức âm lượng được lưu riêng bằng `PlayerPrefs`.

## Công nghệ

| Thành phần | Cấu hình |
|---|---|
| Unity Editor | **6000.3.26f1 — Unity 6.3 LTS** |
| Nền tảng mục tiêu | PC Windows, single-player |
| Ngôn ngữ | C# |
| Render pipeline | Built-in Render Pipeline |
| Input System | `com.unity.inputsystem` **1.20.0** |
| Camera | Cinemachine **3.1.7** |
| Điều hướng AI | AI Navigation **2.0.16**, NavMeshAgent |
| Giao diện | uGUI, TextMeshPro với font SDF tiếng Việt |
| Quản lý asset lớn | Git LFS |

Phiên bản chính xác nằm trong [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt); dependencies nằm trong [manifest.json](Packages/manifest.json). Khi mở project, dùng đúng phiên bản Editor và để Unity khôi phục package đã khai báo.

## Tải và mở project

Cần có **Git**, **Git LFS**, **Unity Hub** và **Unity Editor 6000.3.26f1**. Cài thêm module build Windows phù hợp nếu muốn xuất bản chạy độc lập.

```bash
git lfs install
git clone https://github.com/CAMLC25/EchoesOfTheFog.git
cd EchoesOfTheFog
git lfs pull
```

1. Trong Unity Hub, chọn **Add project from disk** và trỏ tới thư mục `EchoesOfTheFog` chứa `Assets`, `Packages`, `ProjectSettings`.
2. Mở bằng Editor **6000.3.26f1**, chờ import asset và khôi phục package hoàn tất.
3. Mở `Assets/Game/Scenes/Main/MainMenu.unity`, nhấn **Play**.
4. Chọn **Bắt đầu chơi**, xem giới thiệu rồi chọn **Vào Blackwood** để vào màn Rừng hoặc **Trở về** để quay lại menu.

Có thể mở trực tiếp `Level01_Forest.unity` hoặc `Level02_Village.unity` để kiểm tra từng màn. Nếu model/texture không tải đủ sau khi clone, kiểm tra `git lfs pull` trước khi chỉnh lại asset trong Unity.

## Điều khiển

| Phím / thao tác | Chức năng |
|---|---|
| **W A S D** | Di chuyển |
| **Chuột** | Xoay camera |
| **Giữ Shift** | Chạy, tiêu hao thể lực |
| **Space** | Nhảy |
| **Giữ chuột phải** | Ngắm khi đã có súng |
| **Chuột trái** | Bắn khi đang cầm súng hoặc đấm tay không |
| **R** | Nạp đạn từ kho dự trữ |
| **1** | Cất hoặc rút súng đã nhặt |
| **F** | Nhặt vật phẩm, sửa máy phát điện, giải cứu NPC hoặc lên xe theo gợi ý |
| **E** | Dùng một hộp cứu thương và băng bó trong 3 giây |
| **Esc** | Tạm dừng / tiếp tục trong hai màn chính |
| **Phím mũi tên + Enter** | Chọn và kích hoạt nút trong menu |

Khi chuột chưa được khóa, click vào Game View để điều khiển. Ở các scene test độc lập, Esc vẫn thả chuột thay vì mở Pause.

- Mỗi hộp đạn cung cấp **30 viên**; kho dự trữ tối đa **180 viên**. Cần nhặt súng trước khi nhận đạn; đạn nhặt được không tự điền vào băng.
- Nếu kho chỉ còn chỗ cho một phần đạn, hộp giữ lại phần còn dư để nhặt sau.
- Mang tối đa **3 hộp cứu thương**. Elena tạm cất súng và dừng di chuyển khi băng bó. Sau 3 giây, một hộp hồi tối đa **40 máu** nếu Elena còn sống.
- Pause có **Tiếp tục / Chơi lại / Âm thanh / Về menu**. Game Over có **Chơi lại / Về menu**. Mốc lưu nằm ở đầu màn Làng.

## Cấu trúc repository

```text
Assets/
  Game/
    Animations/          # Animation và Animator Controller
    Art/                 # Vật phẩm, mesh/material môi trường của game
    Audio/               # Nhạc, âm thanh môi trường, hiệu ứng và giao diện
    Characters/          # Model nhân vật
    Data/                # Input Actions, cấu hình vũ khí và enemy
    Editor/              # Công cụ dựng, kiểm tra và chụp scene
    Prefabs/             # Player, enemy, vũ khí, vật phẩm
    Scenes/
      Main/              # MainMenu, Level01_Forest, Level02_Village
      Tests/             # AssetValidation, PlayerTest, CombatTest, RunnerTest
    Scripts/             # Gameplay, AI, tương tác, nhiệm vụ và UI
    Tests/               # EditMode và PlayMode tests
    ThirdParty/          # Flooded Grounds, Oddfolk UI, súng, mẫu bào tử và tủ điện
    UI/                  # Hình nền, font và tài nguyên UI
  StreamingAssets/
    GameConfig.csv       # Thông số enemy
  TextMesh Pro/          # Tài nguyên mặc định của TextMesh Pro
Packages/                # Dependencies Unity
ProjectSettings/         # Cấu hình project và danh sách scene build
Docs/                    # Ghi chú kỹ thuật và hướng dẫn từng hệ thống
```

Giữ các file `.meta` khi làm việc với asset để bảo toàn GUID và tham chiếu. Các thư mục `Library`, `Temp`, `Logs`, `UserSettings` và `.utmp` được Git bỏ qua. Công cụ dựng scene trong `Editor` chỉ phục vụ authoring; không cần chạy chúng để chơi các scene đã lưu.

## Kiểm thử và build

Trong Unity, mở **Window → General → Test Runner** để chạy **EditMode** hoặc **PlayMode**. Lượt chạy đầy đủ sau đợt tổ chức asset đạt **23/23 EditMode** và **66/66 PlayMode**. Các lượt kiểm thử sau đó đạt **3/3** cho nhóm test menu và **7/7** cho nhóm test hồi máu, vật phẩm và sửa điện.

Các test màn Làng kiểm tra sửa điện, mở cổng, qua cầu, hộ tống và chơi lại đúng màn. Khi kiểm tra bản chạy độc lập, chơi từ menu đến khi lái xe thoát, rồi kiểm tra **Tiếp tục** sau khi hoàn thành màn Rừng và **Chơi lại** sau khi NPC tử vong.

Để build bản demo, mở **File → Build Profiles**, chọn **Windows**, đặt **Intel 64-bit** và tắt **Development Build**. Giữ ba scene được bật theo thứ tự dưới đây.

1. `Assets/Game/Scenes/Main/MainMenu.unity`
2. `Assets/Game/Scenes/Main/Level01_Forest.unity`
3. `Assets/Game/Scenes/Main/Level02_Village.unity`

Bấm **Build And Run**, xuất `EchoesOfTheFog.exe` vào `Builds/Windows/Demo/`. Khi chia sẻ, nén cả thư mục đầu ra. Người dùng Windows 64-bit giải nén rồi chạy `EchoesOfTheFog.exe`, giữ thư mục `_Data` và các DLL đi cùng. Các scene trong `Scenes/Tests` dùng để phát triển và đứng ngoài danh sách build.

## Tài liệu chi tiết

- [Báo cáo hiện trạng và bàn giao](Docs/Project-Status-Report.md)

- [Scene, Main Menu và giao diện](Docs/Scenes-and-MainMenu.md)
- [Giới thiệu cốt truyện, nhặt súng và nhiệm vụ mở đầu](Docs/Forest-Opening.md)
- [Đạn và cứu thương](Docs/Ammo-and-Medkits.md)
- [Pause và Game Over](Docs/Pause-and-GameOver.md)
- [Thiết kế màn 2 — Village](Docs/Level02-Village.md)
- [Runner AI](Docs/Runner-AI.md)
- [Player, animation và súng](Docs/Player-Animations-Rifle.md)

## Tài nguyên và ghi nhận

- **Flooded Grounds**: môi trường, công trình, cây cối và đạo cụ.
- **Adobe Mixamo**: nhân vật và animation theo tài nguyên đã import vào project.
- **Free Low Poly Weapons**: model súng Gun_31.
- **Universal Animation Library 2 của Quaternius (CC0)**: clip băng bó, chuyển sang Humanoid bằng KinemIQ.
- **TextMeshPro / Liberation Sans**: hiển thị chữ tiếng Việt; giấy phép font tại [LiberationSans - OFL.txt](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt).

Các asset bên thứ ba giữ giấy phép riêng theo gói tài nguyên đi kèm. Repository hiện chưa khai báo giấy phép riêng cho mã nguồn.
