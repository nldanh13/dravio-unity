# DRAVIO — BẢNG PROMPT TẠO NHẠC NỀN, AMBIENCE & 24 SFX BẰNG AI AUDIO

> **Đối chiếu với dự án (2026-11-29) — đọc trước khi dùng prompt:**
>
> - **Đã có file thật:** 51 SFX, 5 ambience và 2 weather đã là bản thu CC0 (PR #163, nguồn từng file ở `Docs/LIVING_WORLD_AUDIO_WEATHER.md`); 4 SFX `QuestClaim`/`PlayerLevelUp` đã là bản thu từ PR #157. **Chỉ 4 bản nhạc `Music/Stem_*` còn là bản tạm** (`PLACEHOLDERS.txt`). Prompt SFX/ambience bên dưới dùng khi muốn thay bằng bản hay hơn.
> - **Định dạng & tên file:** `SanctuaryAudioBank` (dựng bởi `Editor/LivingWorldAudioBuilder.cs`) chỉ nạp **`.wav`** đúng tên, nên lưu `Stem_Meadow.wav`, không phải `.ogg`. Có thể là stereo/44,1 kHz; importer tự nén (Vorbis/ADPCM).
> - **Biến thể:** dự án đặt hậu tố `_A`, `_B`, `_C`, `_D` (không phải `_01`…). Số biến thể: Egg_Wiggle 3, PetPurr 4, Eat 4, EmberPuff 3, Splash 3, Greet 3, Plot_Select 3, Harvest_Pop 4, Skill_Basic 4, UI_WoodClick 4, UI_PageFlip 3, UI_QuestClaim 3, UI_LockedTap 3; còn lại 1 file không hậu tố.
> - **Weather:** file thật tên `Weather/AMB_Weather_Sunshower.wav` (bảng dưới ghi `AMB_CozySunshower`) và còn `Weather/AMB_Weather_PetalBreeze.wav` (gió cánh hoa, chưa có prompt — dùng prompt của `AMB_CherryLeaves` bỏ tiếng chim).
> - **Độ dài:** SFX phải **dưới 2,0 s** (test `LivingWorldAudioTests` kiểm), nên `Veil_Dissolve` (2,4 s), `SunGate_Awaken` (2,6 s) và `UI_PlayerLevelUp` (2,2 s) cần cắt còn ≤ 1,9 s. Ambience/weather hiện là vòng lặp 16 s.
> - **Nhạc:** 4 stem phải **cùng độ dài, khớp mẫu khi lặp** (84 BPM, 8 ô nhịp hoặc bội số) vì `AdaptiveSanctuaryMusic` trộn chéo các lớp đồng thời.
> - **Bước 4 (import):** đã tự động — `LivingWorldAudioImport` đặt Streaming + Vorbis 70 cho Music/Ambience/Weather, Decompress On Load + ADPCM + Force To Mono cho `SFX/`. Không xóa `PLACEHOLDERS.txt`; chỉ xóa dòng của file đã thay, rồi chạy **Dravio > Công cụ > Audio > Build Living World Audio Bank**.
> - **Giấy phép:** kiểm tra điều khoản thương mại của gói Suno/Udio/ElevenLabs bạn dùng trước khi phát hành, và ghi nguồn vào `Docs/LIVING_WORLD_AUDIO_WEATHER.md`.

Tài liệu này cung cấp sẵn toàn bộ **prompt tiếng Anh tối ưu** để bạn copy-paste trực tiếp vào **Suno / Udio** (cho Nhạc nền) và **ElevenLabs Sound Effects** (cho 5 Ambience 3D & 24 SFX), khớp 100% tên file và thư mục trong `DRAVIO_AUDIO_AND_LIVING_WORLD_SPEC.md` (`Assets/Dravio/Audio/LivingWorld/`).

## 1. Bốn lớp Nhạc nền Thích ứng (Suno / Udio — Bật chế độ `Instrumental`)

**Mẹo quan trọng để 4 bản nhạc chuyển mượt không lệch tông:** Luôn giữ chung **`84 BPM, G major pentatonic, instrumental only, no vocals, no drums, seamless ambient loop`** cho cả 4 prompt; sau khi tải về cắt vòng lặp 32–64 nhịp bằng Audacity (thêm fade đầu/cuối `0.15s`) và lưu `.ogg` vào `Assets/Dravio/Audio/LivingWorld/Music/`.

| File đích (`Music/`) | Công cụ gợi ý | Prompt tiếng Anh (Copy-Paste trực tiếp) |
| :--- | :--- | :--- |
| `Stem_Meadow.ogg` | Suno / Udio | `Cozy ancient fantasy game soundtrack, Studio Ghibli inspired meadow theme, warm wooden ocarina melody, gentle acoustic fingerstyle guitar, soft harp arpeggios, 84 BPM, G major pentatonic, peaceful sunlit pastoral atmosphere, breathing pauses between phrases, instrumental only, no vocals, no percussion, clean mix, loopable` |
| `Stem_AquaticAbyss.ogg` | Suno / Udio | `Cozy fantasy underwater bioluminescent cavern game music, soft crystal bells, warm wooden marimba, dreamy shimmering underwater synth pad, gentle harp harmonics, 84 BPM, G major / E minor pentatonic, serene magical glowing reef mood, instrumental only, no vocals, no drums, clean mix, loopable` |
| `Stem_SkyAstral.ogg` | Suno / Udio | `Whimsical floating sky islands and starry astral temple game music, delicate celesta, airy concert harp, soft wind chimes, ethereal warm string pad, 84 BPM, G major pentatonic, uplifting weightless wonder, instrumental only, no vocals, no percussion, clean mix, loopable` |
| `Stem_RuinedPlateau.ogg` | Suno / Udio | `Mysterious yet cozy ancient mossy stone ruins game music, warm solo cello sustained notes, soft distant wooden flute, gentle airy ambient pad, 84 BPM, E minor pentatonic, nostalgic ancient wonder, calm and never scary, instrumental only, no vocals, no drums, clean mix, loopable` |

## 2. Năm âm thanh Môi trường 3D (`Ambience/` — ElevenLabs Sound Effects)

Tạo clip dài `10–15 giây`, lưu `.ogg` vào `Assets/Dravio/Audio/LivingWorld/Ambience/` (hoặc `Weather/` cho tiếng mưa/gió):

| File đích | Prompt tiếng Anh (ElevenLabs Sound Effects) |
| :--- | :--- |
| `AMB_LotusWaterfall.ogg` | `Gentle small sunlit garden waterfall trickling softly into a calm koi pond, peaceful babbling water stream, cozy nature ambience, seamless loop, clean stereo recording, no voices` |
| `AMB_AquaticCascades.ogg` | `Layered tropical waterfalls cascading over mossy terraced rocks into a turquoise lagoon, rich soothing rushing water ambience, peaceful fantasy nature loop, clean audio` |
| `AMB_CrystalHum.ogg` | `Soft magical bioluminescent crystal cavern hum, gentle warm resonant glass harmonic drone with subtle shimmering water drips, soothing cozy fantasy cave ambience, seamless loop` |
| `AMB_WindmillCreak.ogg` | `Gentle high-altitude breeze blowing through canvas windmill sails with soft slow wooden creaking, peaceful floating sky island wind ambience, cozy calm loop` |
| `AMB_CherryLeaves.ogg` | `Soft warm spring breeze rustling gently through cherry blossom tree leaves with very sparse distant cheerful songbirds, peaceful cozy meadow ambience, seamless loop` |
| `AMB_CozySunshower.ogg` *(Weather/)* | `Light cozy warm sunshower rain pattering softly on wooden shingles and lush garden leaves, relaxing gentle rainfall ambience, no thunder, seamless loop` |

## 3. Danh sách 24 SFX Tương tác (`SFX/` — ElevenLabs Sound Effects)

Thiết lập thời lượng **`0.5s – 2.0s`**, tải file `.wav` (hoặc `.ogg`), đặt vào `Assets/Dravio/Audio/LivingWorld/SFX/`. Với các SFX bấm nhiều lần (`Eat`, `Harvest`, `WoodClick`), nên bấm Generate 2–3 lần lấy biến thể `_01`, `_02`, `_03`.

### Nhóm A — Tương tác Rồng (8 SFX)

| File đích (`SFX/`) | Độ dài | Prompt tiếng Anh (ElevenLabs Sound Effects) |
| :--- | :---: | :--- |
| `SFX_Egg_Wiggle.wav` | `0.6s` | `Short cozy ceramic eggshell gently wobbling and tapping on dry twigs in a nest, warm hollow wooden knock, cute fantasy game sound effect` |
| `SFX_Egg_Hatch.wav` | `1.8s` | `Cute fantasy egg cracking open with crisp shell pop followed by a joyful warm sparkling harp chime, magical cozy hatching sound effect` |
| `SFX_Dragon_PetPurr.wav` | `1.2s` | `Adorable baby fantasy dragon making a soft happy purring coo sound like a contented kitten, warm affectionate cozy game creature vocalization` |
| `SFX_Dragon_Eat.wav` | `0.8s` | `Cute small creature happily munching a crisp juicy berry with two light crunches and a happy little chirp, cozy fantasy game sound effect` |
| `SFX_Dragon_LevelUp.wav` | `1.8s` | `Warm uplifting cozy fantasy level up sound, ascending harp arpeggio with soft golden bell sparkles, joyful and gentle, not harsh` |
| `SFX_Dragon_EmberPuff.wav` | `0.8s` | `Playful tiny baby dragon puffing a small warm puff of embers, soft whoosh with gentle cozy fireplace crackle, cute not scary` |
| `SFX_Dragon_Splash.wav` | `1.0s` | `Playful small aquatic creature splashing cleanly into clear turquoise pond water, bright bubbly water plop and gentle ripples, cozy game SFX` |
| `SFX_Dragon_Greet.wav` | `1.2s` | `Two cute tiny fantasy creatures greeting each other with cheerful melodic chirps and trills, warm friendly cozy game sound effect` |

### Nhóm B — Xây dựng & Thế giới Đảo (6 SFX)

| File đích (`SFX/`) | Độ dài | Prompt tiếng Anh (ElevenLabs Sound Effects) |
| :--- | :---: | :--- |
| `SFX_Plot_Select.wav` | `0.5s` | `Warm soft wooden block tap with a subtle mellow marimba tone, clean cozy game tile selection sound effect` |
| `SFX_Habitat_Build.wav` | `1.2s` | `Satisfying cozy wooden structure thudding gently onto grass with a soft rustle of leaves and warm wooden chime, island builder placement SFX` |
| `SFX_Habitat_Upgrade.wav` | `1.6s` | `Two quick rhythmic wooden hammer taps followed by a bright warm wooden xylophone chord, cozy building upgrade complete SFX` |
| `SFX_Harvest_Pop.wav` | `0.5s` | `Crisp satisfying bubbly wooden pop with a bright soft marimba sparkle, cozy resource collection coin chime` |
| `SFX_Veil_Dissolve.wav` | `2.4s` | `Magical soft gust of warm wind parting thick clouds with a sweeping ethereal harp glissando and gentle chimes, cozy zone unlock reveal SFX` |
| `SFX_SunGate_Awaken.wav` | `2.6s` | `Ancient mossy stone archway awakening with a warm low stone hum swelling into a radiant golden bell resonance and shimmering wind chimes` |

### Nhóm C — Kỹ năng & Chiến đấu PvE (4 SFX)

| File đích (`SFX/`) | Độ dài | Prompt tiếng Anh (ElevenLabs Sound Effects) |
| :--- | :---: | :--- |
| `SFX_Skill_Basic.wav` | `0.6s` | `Crisp light stylized wind whoosh and soft padded impact thump, friendly cozy turn-based fantasy game basic attack SFX` |
| `SFX_Skill_Shield.wav` | `1.2s` | `Shimmering translucent aqua crystal shield forming with clean musical glass chimes and soft resonant bell, cozy fantasy magic buff SFX` |
| `SFX_Skill_Heal.wav` | `1.4s` | `Gentle soothing healing breeze with warm wind chimes and rising soft harp shimmer, cozy fantasy restorative magic SFX` |
| `SFX_Skill_Astral.wav` | `1.8s` | `Sparkling cascade of tiny starlight meteors falling with dreamy celesta bells and soft cosmic shimmer, cozy fantasy ultimate skill SFX` |

### Nhóm D — Giao diện Giấy da & Gỗ (6 SFX)

| File đích (`SFX/`) | Độ dài | Prompt tiếng Anh (ElevenLabs Sound Effects) |
| :--- | :---: | :--- |
| `SFX_UI_WoodClick.wav` | `0.4s` | `Soft rounded wooden button click, warm tactile mahogany tap, clean cozy fantasy UI sound effect` |
| `SFX_UI_PageFlip.wav` | `0.7s` | `Crisp thick parchment book page turning cleanly, warm acoustic paper rustle for fantasy passport journal UI` |
| `SFX_UI_ModalOpen.wav` | `0.6s` | `Gentle wooden drawer sliding open with a soft parchment whoosh, cozy UI panel open sound effect` |
| `SFX_UI_QuestClaim.wav` | `1.2s` | `Joyful handful of golden chimes and warm marimba chord, rewarding cozy achievement claim sound effect` |
| `SFX_UI_PlayerLevelUp.wav` | `2.2s` | `Warm celebratory cozy fantasy fanfare with wooden flute, harp flourish, and gentle golden bells, uplifting milestone sound` |
| `SFX_UI_LockedTap.wav` | `0.4s` | `Soft muted dull wooden knock, gentle low-pitched tap indicating locked item, polite and non-harsh cozy UI SFX` |

## 4. Quy chuẩn Import nhanh vào Unity (`Assets/Dravio/Audio/LivingWorld/`)

1. Xóa file `PLACEHOLDERS.txt` sau khi chép đủ file thật vào `Music/`, `Ambience/`, `Weather/` và `SFX/`.
2. Chọn toàn bộ file trong `Music/`, `Ambience/`, `Weather/` → Inspector: **`Load Type = Streaming`**, **`Compression Format = Vorbis`**, **`Quality = 70`**.
3. Chọn toàn bộ file trong `SFX/` → Inspector: **`Load Type = Decompress On Load`**, **`Compression Format = ADPCM`**, tắt `Force To Mono` chỉ với các file hiệu ứng không gian, bật `Force To Mono` cho toàn bộ `SFX_UI_*` để tiết kiệm RAM.
