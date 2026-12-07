DRAVIO — GOI TAI NGUYEN HYBRID 2.5D (CACH 2: BAN DO & CONG TRINH 2D PNG + RONG 3D NHE)
========================================================================================

Cau truc goi:
- 00_WorldMaps/
  * T_Dravio_WorldMap_Clean_16x9.jpg  : Ban do nen 5 tang sach (da xoa rong & nha dong de dat luoi Clash of Clans)
  * T_Dravio_ScenicBackdrop_16x9.jpg  : Phong nen nui/may/troi sao Parallax
  * T_Dravio_Grass_Seamless.jpg       : Texture co lien mach
- 01_Buildings_Core_PNG/              : 8 Sprite PNG tach nen trong suot (Nha Chinh Lv1/Lv2/Lv3, Nha Kinh, To Trung, Sap Bep, Choi Ho Sen, Gian Giao)
- 02_Habitats_And_Landmarks_PNG/      : 9 Sprite PNG tach nen (Habitat Lv1/Lv3, 5 Ky Quan, Coi Xay Gio, Cau Da)
- 03_Nature_And_SetDressing_PNG/      : 6 Sprite PNG tach nen (Cay Anh Dao, Cay Xanh, San Ho, Nam Phat Sang, Bui Co Da, Hoa Sen)
- 04_Dragon_Portraits_UI_PNG/         : 3 Chan dung rong PNG tach nen cho Ho Chieu Rong & UI (trong map giu model Rong 3D nhe)

Huong dan Import vao Unity 6:
1. Keo toan bo 4 thu muc PNG vao Assets/Dravio/Art/Sprites25D/.
2. Chon tat ca file PNG -> Inspector: Texture Type = Sprite (2D and UI), Pivot = Bottom, Pixels Per Unit = 100, Alpha Is Transparency = ON.
3. Dung Orthographic Camera (hoac Perspective FOV 15 deg) nhin vao T_Dravio_WorldMap_Clean_16x9 (48 x 27 units), dat cac Sprite cong trinh theo Y-Sorting (sortingOrder = -(int)(y * 100)), va dat 3 model Rong 3D nhe o Z = -1.5 voi bong elip mem duoi chan.
