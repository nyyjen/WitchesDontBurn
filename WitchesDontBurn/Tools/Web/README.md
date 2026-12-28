# Broom Patrol!! Web

本分支建置 **1.1.4-rc1**，同一個 ZIP 支援觸控與鍵鼠。請先閱讀[觸控操作和測試步驟](TOUCH.md)。下方 1.1.3 的驗收結果僅適用於先前的公開版本。

## 隔離建置

Unity 6000.2.7f2，安裝同版 Web Build Support。從包含 Assets 的目錄執行下列 PowerShell 命令，使用新的外部空路徑。需要 Python 3.10 以上及本機已獲授權的原始 Wwise WAV。不要將副本或 WAV 加入版本庫。

```powershell
$work = Join-Path $env:TEMP ("PatrolWeb-" + [guid]::NewGuid())
python Tools/Web/stage.py $work
$unity = "C:\Program Files\Unity\Hub\Editor\6000.2.7f2\Editor\Unity.exe"
Start-Process $unity -WindowStyle Hidden -Wait -ArgumentList "-batchmode -buildTarget WebGL -projectPath `"$work`" -executeMethod BuildItch.Run -logFile `"$work\build.log`""
python Tools/Web/pack_tests.py
python Tools/Web/pack.py "$work/WebCandidate" "$work/Patrol.zip"
```

副本排除 Windows、Mac 的原生 Wwise 和音庫，移除發行場景內的 Wwise 元件及呼叫，啟用 Unity Audio。PatrolAudio 使用專案既有的選單、遊戲、結算、環境、操作音效及求救聲，首次輸入後播放。這套 Web 混音不包含 Wwise 的完整動態混音。Windows 原專案保持不變。

## 1.1.3 本機 Chrome 測試紀錄

將 ZIP 解壓到獨立測試目錄的 site/WebCandidate，將 preview.html 放在 site 下。將 browser.js 複製到測試目錄，安裝 playwright-core 1.56.1 和 Chrome 後，從該目錄執行 `node browser.js evidence`。測試使用臨時本機伺服器、獨立 Chrome、實際鍵鼠事件與 Web Audio 訊號檢查，不使用遊戲內測試指令。以畫面中的火焰找尋目標，隨機事件及幀率會影響結果，需檢視輸出畫面與紀錄。

- 下載版 ZIP 共 17 檔，根目錄 index.html，未壓縮的 Unity data 和 wasm，ZIP CRC 通過。SHA-256 `67beb5a154be6e7624eed2660f004ca896720c117df87a7bf2c6c843a04e13fa`。
- 960×540 iframe 經選單進場，WASD、短按搬運落地加 100 分、長按噴水、右鍵變貓、空白鍵叫車、Esc 暫停與恢復、全螢幕切換、重新聚焦後瞄準、結算與 R 重玩。測得首次互動前無訊號，之後有音樂與音效。檢查 [Web Audio 紀錄](signals.txt)、[噴水](water.png)、[變貓](cat.png)、[結算](score.png)、[重玩](replay.png)。
- 無頭 Chrome 的軟體渲染器顯示 Hidden/CoreSRP/CoreCopy、Hidden/Universal/HDRDebugView 不支援，畫面仍正常。部分聲音首次載入前有長度查詢警告。測試外框缺 favicon.ico，遊戲資源無 404。這份檢查不代表實際 itch.io、其他瀏覽器或行動裝置已驗收。
