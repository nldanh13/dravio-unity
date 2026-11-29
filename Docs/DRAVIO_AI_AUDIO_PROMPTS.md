# DRAVIO — BẢNG PROMPT TẠO NHẠC NỀN, AMBIENCE & 24 SFX BẰNG AI AUDIO (ĐÃ ĐỒNG BỘ PR #157 & #163)

Tài liệu này cung cấp **prompt tiếng Anh tối ưu** cho **Suno / Udio** (4 lớp nhạc nền — **phần duy nhất hiện vẫn là bản tạm**) và **ElevenLabs Sound Effects** (để nâng cấp các file Ambience/Weather/SFX đã có sẵn bản thu thật từ PR #157 & #163 nếu muốn hay hơn), khớp **100%** với quy ước nạp file tự động của [**dravio-unity**](https://github.com/nldanh13/dravio-unity).

## Quy tắc kỹ thuật bắt buộc (Nếu sai game sẽ KHÔNG nạp được)

1. **Định dạng bắt buộc là `.wav` (KHÔNG dùng `.ogg`):** Mọi file âm thanh đều phải lưu đuôi `.wav` (stereo, `44.1 kHz` đều được — Unity tự động nén khi import).
2. **Chỉ còn nhạc nền là bản tạm** — cách đơn giản là 1 file `Music_Main.wav` (mục 1A); 4 lớp `Stem_*.wav` (mục 1B) là tùy chọn nâng cao: Toàn bộ `SFX`, `Ambience` và `Weather` đều đã có bản thu thật trong PR #157 & #163. Các prompt ở Mục 2 và Mục 3 chỉ dùng khi bạn muốn thay thế bằng bản thu hay hơn.
3. **4 bản nhạc nền phải có độ dài BẰNG NHAU CHÍNH XÁC và lặp khít (Seamless Loop):** Vì game phát chồng cả 4 lớp cùng lúc để crossfade mượt, bạn cần cắt 4 file `Stem_*.wav` về **cùng số mẫu/độ dài chính xác từng mili-giây** (ví dụ đúng `32` hoặc `64` nhịp ở `84 BPM`), thêm fade đầu/cuối cực ngắn (`0.05–0.10s`) nếu cần để không bị tiếng "tách" khi lặp.
4. **Quy ước hậu tố biến thể là `_A`, `_B`, `_C`, `_D`:** Tuyệt đối **không dùng `_01`, `_02`**.
5. **Mọi file SFX bắt buộc dài DƯỚI `2.0 giây` (`< 2.0s`):** Có unit test kiểm tra giới hạn này — nếu `Veil_Dissolve`, `SunGate_Awaken` hoặc `UI_PlayerLevelUp` dài hơn `2.0s`, hãy cắt gọn về khoảng **`1.85s – 1.95s`**.
6. **Quy trình thay file vào Unity (Import tự động):**
   * Không cần chỉnh Inspector bằng tay (hệ thống import đã tự động hóa).
   * **Không xóa toàn bộ `PLACEHOLDERS.txt`:** Chỉ xóa đúng dòng của file bạn vừa thay bằng bản thu mới, sau đó chạy lệnh **`Build Living World Audio Bank`** trong menu Editor.
7. **Kiểm tra giấy phép thương mại:** Trước khi phát hành thương mại, hãy kiểm tra lại điều khoản bản quyền thương mại của gói Suno / Udio / ElevenLabs bạn đang sử dụng.

---

## 1A. Cách đơn giản: chỉ 1 file nhạc nền (`Music/Music_Main.wav`) — KHUYÊN DÙNG

Chỉ cần **một** file `Assets/Dravio/Audio/LivingWorld/Music/Music_Main.wav`. Khi bank có file này, game phát duy nhất bản đó với âm lượng đều (fade-in 2 s lúc vào game), **hết bài thì nghỉ đúng 3 giây rồi phát lại** (`AdaptiveMusicMix.MainThemeRestSeconds`), và bỏ qua 4 lớp `Stem_*`. Vì có quãng nghỉ nên **không cần lặp khít**: cuối bài cứ fade-out tự nhiên 1–2 s. Chép file xong chạy **Build Living World Audio Bank** (không cần sửa `PLACEHOLDERS.txt`).

### 5 nguyên tắc nhạc nền cozy (cách các game cozy hàng đầu làm)

Nhạc game không "tranh sân khấu" mà làm nền ôm lấy tiếng tương tác:

1. **Khoảng thở (negative space):** chỉ 2–3 nhạc cụ mộc (sáo gỗ ocarina, guitar acoustic, đàn hạc), có quãng lắng giữa các câu nhạc để nhường chỗ cho tiếng thác, lá cây, tiếng rồng.
2. **Ngũ cung, tiết tấu đều:** `G major pentatonic` (không bán âm gắt), `75–88 BPM` (Dravio dùng **84 BPM**) để nghe 2 giờ vẫn thư thái; không có "điệp khúc" cao trào kiểu pop.
3. **Không tranh dải tần với SFX:** tiếng nút gỗ, thu hoạch, rồng kêu ở dải trung-cao, thác nước ở dải cao → **không trống/bộ gõ, không bass dập nặng, không tiếng kim loại chói**.
4. **Độ dài điểm vàng `1:45 – 2:15`:** dưới 1 phút lặp quá nhanh gây nhàm; trên 3 phút AI hay "lạc đề" (đổi nhịp, đẩy cao trào cuối bài). Ở 84 BPM, 40 ô nhịp ≈ 1:54 — cắt ở ranh giới ô nhịp, cộng quãng nghỉ 3 s của game.
5. **Năng lượng đều từ đầu đến cuối (flat-ish dynamics):** không bùng nổ hoành tráng giữa bài, để người chơi không bị phân tâm khi đọc Hộ chiếu hay lai tạo rồng.

| File đích (`Music/`) | Công cụ gợi ý | Prompt tiếng Anh (Copy-Paste trực tiếp) |
| :--- | :--- | :--- |
| `Music_Main.wav` | Suno / Udio (bật `Instrumental`) | `Cozy fantasy dragon sanctuary game background music, Studio Ghibli inspired, only three warm acoustic instruments: soft wooden ocarina melody, gentle fingerstyle acoustic guitar, light harp arpeggios, 84 BPM, G major pentatonic, sparse arrangement with long breathing pauses between phrases, steady calm energy from start to finish, no build-up, no climax, no drums, no percussion, no heavy bass, no metallic or harsh sounds, soft mid-low register, warm intimate clean mix, instrumental only, no vocals, 2 minutes, gentle fade-out ending` |

**Mẹo chọn bản:** tạo 3–4 lần, chọn bản đều nhất (không có đoạn to vọt). Nghe thử cùng tiếng thác/lá cây trong game: nếu nhạc che mất tiếng nút gỗ hay tiếng rồng thì bản đó quá dày. Cắt về `1:45–2:15` ở cuối một câu nhạc, fade-out 1–2 s, lưu **`.wav`**.

## 1B. (Nâng cao) Bốn lớp Nhạc nền Thích ứng (`Music/Stem_*` — chỉ dùng khi KHÔNG có `Music_Main.wav`)

Đặt vào `Assets/Dravio/Audio/LivingWorld/Music/`. Giữ chung **`84 BPM, G major pentatonic, instrumental only, no vocals, no drums`** để cả 4 lớp hòa âm khớp nhau khi crossfade, và cắt về **đúng 1 độ dài bằng nhau tuyệt đối**.

| File đích (`Music/`) | Công cụ gợi ý | Prompt tiếng Anh (Copy-Paste trực tiếp) |
| :--- | :--- | :--- |
| `Stem_Meadow.wav` | Suno / Udio | `Cozy ancient fantasy game soundtrack, Studio Ghibli inspired meadow theme, warm wooden ocarina melody, gentle acoustic fingerstyle guitar, soft harp arpeggios, 84 BPM, G major pentatonic, peaceful sunlit pastoral atmosphere, breathing pauses between phrases, instrumental only, no vocals, no percussion, clean mix, loopable` |
| `Stem_AquaticAbyss.wav` | Suno / Udio | `Cozy fantasy underwater bioluminescent cavern game music, soft crystal bells, warm wooden marimba, dreamy shimmering underwater synth pad, gentle harp harmonics, 84 BPM, G major / E minor pentatonic, serene magical glowing reef mood, instrumental only, no vocals, no drums, clean mix, loopable` |
| `Stem_SkyAstral.wav` | Suno / Udio | `Whimsical floating sky islands and starry astral temple game music, delicate celesta, airy concert harp, soft wind chimes, ethereal warm string pad, 84 BPM, G major pentatonic, uplifting weightless wonder, instrumental only, no vocals, no percussion, clean mix, loopable` |
| `Stem_RuinedPlateau.wav` | Suno / Udio | `Mysterious yet cozy ancient mossy stone ruins game music, warm solo cello sustained notes, soft distant wooden flute, gentle airy ambient pad, 84 BPM, E minor pentatonic, nostalgic ancient wonder, calm and never scary, instrumental only, no vocals, no drums, clean mix, loopable` |

---

## 2. Âm thanh Môi trường 3D & Thời tiết (`Ambience/` & `Weather/` — Đã có bản thật, dùng nếu muốn nâng cấp)

Lưu định dạng `.wav` dài `10–15 giây` (seamless loop):

| File đích | Thư mục | Prompt tiếng Anh (ElevenLabs Sound Effects) |
| :--- | :--- | :--- |
| `AMB_LotusWaterfall.wav` | `Ambience/` | `Gentle small sunlit garden waterfall trickling softly into a calm koi pond, peaceful babbling water stream, cozy nature ambience, seamless loop, clean stereo recording, no voices` |
| `AMB_AquaticCascades.wav` | `Ambience/` | `Layered tropical waterfalls cascading over mossy terraced rocks into a turquoise lagoon, rich soothing rushing water ambience, peaceful fantasy nature loop, clean audio` |
| `AMB_CrystalHum.wav` | `Ambience/` | `Soft magical bioluminescent crystal cavern hum, gentle warm resonant glass harmonic drone with subtle shimmering water drips, soothing cozy fantasy cave ambience, seamless loop` |
| `AMB_WindmillCreak.wav` | `Ambience/` | `Gentle high-altitude breeze blowing through canvas windmill sails with soft slow wooden creaking, peaceful floating sky island wind ambience, cozy calm loop` |
| `AMB_CherryLeaves.wav` | `Ambience/` | `Soft warm spring breeze rustling gently through cherry blossom tree leaves with very sparse distant cheerful songbirds, peaceful cozy meadow ambience, seamless loop` |
| `AMB_Weather_Sunshower.wav` | `Weather/` | `Light cozy warm sunshower rain pattering softly on wooden shingles and lush garden leaves, relaxing gentle rainfall ambience, no thunder, seamless loop` |
| `AMB_Weather_PetalBreeze.wav` | `Weather/` | `Soft warm spring breeze swirling gently through cherry blossom petals and sunlit meadow grass, airy soothing wind ambience, no harsh gusts, seamless loop` |

---

## 3. Danh sách 24 SFX Tương tác (`SFX/` — Đã có bản thật, dùng nếu muốn nâng cấp)

* **Bắt buộc:** Lưu `.wav`, độ dài **nghiêm ngặt dưới `2.0s`** (nếu dài hơn sẽ fail test).
* **Quy ước biến thể:** Đặt hậu tố **`_A`, `_B`, `_C`, `_D`** (ví dụ `SFX_Dragon_Eat_A.wav`, `SFX_Dragon_Eat_B.wav`) theo đúng số biến thể đã khai báo trong dự án.

### Nhóm A — Tương tác Rồng (8 SFX)

| Mã File (`SFX/*.wav`) | Độ dài tối đa | Prompt tiếng Anh (ElevenLabs Sound Effects) |
| :--- | :---: | :--- |
| `SFX_Egg_Wiggle` *(có thể thêm `_A`, `_B`...)* | `0.6s` | `Short cozy ceramic eggshell gently wobbling and tapping on dry twigs in a nest, warm hollow wooden knock, cute fantasy game sound effect` |
| `SFX_Egg_Hatch` | `1.8s` | `Cute fantasy egg cracking open with crisp shell pop followed by a joyful warm sparkling harp chime, magical cozy hatching sound effect` |
| `SFX_Dragon_PetPurr` | `1.2s` | `Adorable baby fantasy dragon making a soft happy purring coo sound like a contented kitten, warm affectionate cozy game creature vocalization` |
| `SFX_Dragon_Eat` | `0.8s` | `Cute small creature happily munching a crisp juicy berry with two light crunches and a happy little chirp, cozy fantasy game sound effect` |
| `SFX_Dragon_LevelUp` | `1.8s` | `Warm uplifting cozy fantasy level up sound, ascending harp arpeggio with soft golden bell sparkles, joyful and gentle, not harsh` |
| `SFX_Dragon_EmberPuff` | `0.8s` | `Playful tiny baby dragon puffing a small warm puff of embers, soft whoosh with gentle cozy fireplace crackle, cute not scary` |
| `SFX_Dragon_Splash` | `1.0s` | `Playful small aquatic creature splashing cleanly into clear turquoise pond water, bright bubbly water plop and gentle ripples, cozy game SFX` |
| `SFX_Dragon_Greet` | `1.2s` | `Two cute tiny fantasy creatures greeting each other with cheerful melodic chirps and trills, warm friendly cozy game sound effect` |

### Nhóm B — Xây dựng & Thế giới Đảo (6 SFX)

| Mã File (`SFX/*.wav`) | Độ dài tối đa | Prompt tiếng Anh (ElevenLabs Sound Effects) |
| :--- | :---: | :--- |
| `SFX_Plot_Select` | `0.5s` | `Warm soft wooden block tap with a subtle mellow marimba tone, clean cozy game tile selection sound effect` |
| `SFX_Habitat_Build` | `1.2s` | `Satisfying cozy wooden structure thudding gently onto grass with a soft rustle of leaves and warm wooden chime, island builder placement SFX` |
| `SFX_Habitat_Upgrade` | `1.6s` | `Two quick rhythmic wooden hammer taps followed by a bright warm wooden xylophone chord, cozy building upgrade complete SFX` |
| `SFX_Harvest_Pop` | `0.5s` | `Crisp satisfying bubbly wooden pop with a bright soft marimba sparkle, cozy resource collection coin chime` |
| `SFX_Veil_Dissolve` | **`1.9s` (`< 2.0s`)** | `Magical soft gust of warm wind parting clouds with a quick sweeping ethereal harp glissando and gentle chimes, under 2 seconds, cozy zone unlock reveal SFX` |
| `SFX_SunGate_Awaken` | **`1.9s` (`< 2.0s`)** | `Ancient stone archway awakening with a brief warm stone hum swelling into a radiant golden bell chime, crisp under 2 seconds` |

### Nhóm C — Kỹ năng & Chiến đấu PvE (4 SFX)

| Mã File (`SFX/*.wav`) | Độ dài tối đa | Prompt tiếng Anh (ElevenLabs Sound Effects) |
| :--- | :---: | :--- |
| `SFX_Skill_Basic` | `0.6s` | `Crisp light stylized wind whoosh and soft padded impact thump, friendly cozy turn-based fantasy game basic attack SFX` |
| `SFX_Skill_Shield` | `1.2s` | `Shimmering translucent aqua crystal shield forming with clean musical glass chimes and soft resonant bell, cozy fantasy magic buff SFX` |
| `SFX_Skill_Heal` | `1.4s` | `Gentle soothing healing breeze with warm wind chimes and rising soft harp shimmer, cozy fantasy restorative magic SFX` |
| `SFX_Skill_Astral` | `1.8s` | `Sparkling cascade of tiny starlight meteors falling with dreamy celesta bells and soft cosmic shimmer, cozy fantasy ultimate skill SFX` |

### Nhóm D — Giao diện Giấy da & Gỗ (6 SFX)

| Mã File (`SFX/*.wav`) | Độ dài tối đa | Prompt tiếng Anh (ElevenLabs Sound Effects) |
| :--- | :---: | :--- |
| `SFX_UI_WoodClick` | `0.4s` | `Soft rounded wooden button click, warm tactile mahogany tap, clean cozy fantasy UI sound effect` |
| `SFX_UI_PageFlip` | `0.7s` | `Crisp thick parchment book page turning cleanly, warm acoustic paper rustle for fantasy passport journal UI` |
| `SFX_UI_ModalOpen` | `0.6s` | `Gentle wooden drawer sliding open with a soft parchment whoosh, cozy UI panel open sound effect` |
| `SFX_UI_QuestClaim` | `1.2s` | `Joyful handful of golden chimes and warm marimba chord, rewarding cozy achievement claim sound effect` |
| `SFX_UI_PlayerLevelUp` | **`1.9s` (`< 2.0s`)** | `Warm celebratory cozy fantasy fanfare with wooden flute, quick harp flourish, and golden bells, concise under 2 seconds` |
| `SFX_UI_LockedTap` | `0.4s` | `Soft muted dull wooden knock, gentle low-pitched tap indicating locked item, polite and non-harsh cozy UI SFX` |
---

## Phụ lục — Tên file chính xác trong `SFX/` (55 file)

Bank chỉ nạp file **đúng tên** dưới đây. Cue có nhiều biến thể **bắt buộc** có hậu tố (ví dụ `SFX_Egg_Wiggle_A.wav`; một file `SFX_Egg_Wiggle.wav` không hậu tố sẽ không được nạp). Cue một biến thể thì **không** có hậu tố.

| Cue | Số biến thể | Tên file |
| :--- | :---: | :--- |
| `SFX_Egg_Wiggle` | 3 | `_A`, `_B`, `_C` |
| `SFX_Dragon_PetPurr` | 4 | `_A` … `_D` |
| `SFX_Dragon_Eat` | 4 | `_A` … `_D` |
| `SFX_Dragon_EmberPuff` | 3 | `_A`, `_B`, `_C` |
| `SFX_Dragon_Splash` | 3 | `_A`, `_B`, `_C` |
| `SFX_Dragon_Greet` | 3 | `_A`, `_B`, `_C` |
| `SFX_Plot_Select` | 3 | `_A`, `_B`, `_C` |
| `SFX_Harvest_Pop` | 4 | `_A` … `_D` |
| `SFX_Skill_Basic` | 4 | `_A` … `_D` |
| `SFX_UI_WoodClick` | 4 | `_A` … `_D` |
| `SFX_UI_PageFlip` | 3 | `_A`, `_B`, `_C` |
| `SFX_UI_QuestClaim` | 3 | `_A`, `_B`, `_C` |
| `SFX_UI_LockedTap` | 3 | `_A`, `_B`, `_C` |
| `SFX_Egg_Hatch`, `SFX_Dragon_LevelUp`, `SFX_Habitat_Build`, `SFX_Habitat_Upgrade`, `SFX_Veil_Dissolve`, `SFX_SunGate_Awaken`, `SFX_Skill_Shield`, `SFX_Skill_Heal`, `SFX_Skill_Astral`, `SFX_UI_ModalOpen`, `SFX_UI_PlayerLevelUp` | 1 | không hậu tố |

Nguồn của các bản thu hiện có: `Docs/LIVING_WORLD_AUDIO_WEATHER.md`.
