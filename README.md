# 民國亂世 (Wars in the Early Republic of China)

民國初年背景的 3D 開放世界遊戲，玩法參考《騎馬與砍殺》，地圖與通緝系統參考 GTA。

- 12 個國家與軍閥互相征戰，可以從軍、跑商、招兵、攻城，最後自立為王
- 騎馬、開車、近戰與射擊，各地有自己的法令與巡警
- 夥伴、傳奇高手、裝備、物品欄、物品庫、多個存檔欄位

人物、地名與事件皆為虛構。

## 需求

- Unity 6000.0.44f1（Windows）
- Blender 4.5 以上（只有要重新產生模型時才需要）

## 執行

用 Unity Hub 開啟 `MinguoRider` 資料夾，打開 `Assets/Main.unity` 後按播放。

輸出 Windows 版並執行自動測試：

```powershell
.\build_and_test.ps1
```

重新產生貼圖與模型：

```powershell
blender --background --python blender\make_textures.py -- MinguoRider\Assets\Resources\Textures blender\preview
blender --background --python blender\build_models.py -- MinguoRider\Assets\Resources\Models blender\preview
```

## 資料夾

| 路徑 | 內容 |
| --- | --- |
| `MinguoRider/Assets/Scripts` | 遊戲程式 |
| `MinguoRider/Assets/Resources` | 模型與著色器 |
| `blender` | 產生模型的 Python 程式與預覽圖 |
| `build_and_test.ps1` | 輸出與自動測試 |