# Witches Don’t Burn｜BUG-01 整合修復任務

狀態：第二輪回歸已完成，詳見文末驗收紀錄。基準為 Git d872eca 加上現有工作區變更，Unity 6000.2.7f2。先保留未提交內容，勿改 BroomPatrol1.0、升級套件或替換音樂。以下路徑相對 Assets。

掃描 28 個遊戲腳本、8 個場景（含復原、範例）、25 個 Prefab、12 個 Controller、34 個動畫片段，並核對輸入、標籤、Build Settings、Wwise 事件與音庫。排除第三方套件內部程式。正式入口為 Scenes/StartMenu → Play → Player/playerTest。這是靜態檢查，重現步驟供驗收使用，尚未在 Unity 實測。每項修復後須記錄版本、實際結果和 Console，再勾選。

## P0 優先恢復音樂、畫面與救援

- [x] 01 音庫引用失效。GameManager.prefab 與 Player/playerTest.unity 覆寫都指向 c794d233aa4394dfea3fb85795e20ef5，Assets 找不到對應 meta。對照 StartMenu 的 WDB_MasterSB（9ff7a6cc6f8cf2c4c864119572c32071），同步修正兩處並確認載入與卸載配對。從選單進關及直接開關卡都應能載入事件，無 Missing Reference。
- [x] 02 女巫動作沒有畫面資料。Player/Witch 1.prefab 使用 Player/animation/Witch.controller，Fly、Cast 及 CarryBoy/Girl/Man/Woman/Elder/Fish/Puppy 共 9 個片段沒有關鍵幀。使用 Player/sprite 既有圖像補綁。逐一搬運七種 NPC、施法、潑水後回飛，每種姿勢正確且不殘留上一張圖。
- [x] 03 救護車無法叫出。GameManager.prefab 與關卡未設定 ambulancePrefab、ambulanceSpawnPoint。GameManager.cs 在檢查引用前已扣次數。配置生成點及車輛，成功生成才計次。空白鍵前三次各出一輛，第四次拒絕，缺引用不扣次數。
- [x] 04 施法扣兩次。Scripts/witchStateMachine/CastState.cs:35 與 NPC/NPCBehaviour.cs:364–371 重複檢查及扣除。剩 1 次時第一處扣完，第二處直接返回。統一在成功變身時扣次，驗證 9→8、1→0 均成功，空點和中斷不扣。
- [x] 05 搬運中右鍵空點也會放人並加分。WitchController.cs:97 無條件切 Cast，CarryState.OnExit → SetCarried(false) → OnDropped 直接計分。將安全落地與狀態退出分開，空中切換、無效施法和潑水不得誤救或重複得分。

## P1 遊戲規則與狀態一致性

- [x] 06 女性誤用男性動畫及求救聲。CarryState.cs、NPCBehaviour.cs:132 先匹配 men/man，women/woman 也命中。改精確分類，驗證 women 觸發 CarryWoman 與 VO_Help_Woman，men 保持男性。
- [x] 07 行走參數類型錯。NPCBehaviour.cs:262–263 同時呼叫 SetTrigger、SetBool，五個人物 Controller 的 isWalking 都是 Bool。只寫正確類型，放人後無 Animator 警告。
- [x] 08 動物當人計分。Window/WindowManager.EnsureNPCComponents 沒套用 isPet，dog、fish 動態新增 NPCBehaviour 預設 isHuman=true。初始化類型，並修正 OnDropped 的魚分支跳過計分。人 200、動物 100，連續五人加 500、七動物加 350，混合序列重置。
- [x] 09 潑水不消耗水。PourSmallState.cs 未檢查水量，PourBigState.cs 只檢查，兩者皆未扣水。統一檢查和消耗，耗量依設計確認。零水時近遠皆不能滅火，拾水 +1/+3，上限 6。
- [x] 10 判定與命中不同。WitchController.TryPourWater 從角色中心選窗，兩個 Pour 狀態由水平偏移 1.5 的位置重新選窗。鎖定同一目標，測兩窗相鄰、左右轉向及距離邊界，確認動畫與受水窗口一致。
- [x] 11 窗口仍能控制已搬走的 NPC。WindowBehaviour.currentNPC 與父子關係在 SetCarried(true) 未解除。接近跳樓時間搬走，原窗不得再 ForceJump、停用或重新選取該 NPC。
- [x] 12 滅火後重生可覆蓋舊住戶。WindowBehaviour.ExtinguishFire 清火未清住戶，WindowManager.CreateFireEvent 只看火勢。帶人窗口熄火後再次起火，確保每窗最多一名待救者，依設計決定原住戶去向。
- [x] 13 燒毀狀態矛盾。SetBurntWindow 設 isBurnt，ExtinguishFire 仍能降低 timeOnFire，HasBurntDown 會變回 false，燒毀計數未回復。燒毀後再潑水和重燃，確認畫面、可生成性與總數一致。
- [x] 14 車輛救援路徑分裂。Player/Ambulance.prefab 掛 AmbulanceMove，直接銷毀落地 NPC，Scripts/AmbulanceBehaviour 才有傷員判斷及計分。整合單一救援流程，車經過傷員只計一次，正常行走者不消失。
- [x] 15 NPC 地面遮罩未初始化。WindowManager 只給 NPCfalling 設定遮罩，NPCBehaviour.CheckIfOnGround 使用預設零遮罩。統一指定 Ground，驗證窗台、空中和地面判斷。
- [x] 16 無滑鼠時長按攻擊可空參照。WitchController.TryPourWater 與兩個 Pour 狀態直接讀 Mouse.current。拔除滑鼠後長按 Enter 或手把攻擊，不應拋例外或消耗資源。
- [x] 17 連點施法會重設計時。WitchBehavior.TransitionState 允許相同狀態重入，CastState 在 0.1 秒後才執行效果。快速連點兩個目標，驗證一次有效施法只執行一次且資源一致。

## P2 次要與舊資產

- [x] 18 Player/Witch.prefab 仍引用已刪除的 CharacterController 和 PlayerInputHandler，已對照 Git 原始 GUID。正式關卡使用 Witch 1。確認舊 Prefab 用途後遷移或移除失效元件，勿還原舊輸入覆蓋新系統。
- [x] 19 Scripts/TimerBehavior.cs 正值減 deltaTime 後可短暫為負。剩餘時間低於一幀時測試，顯示應停在 00:00。
- [x] 20 WindowManager 的 NPCs 只加入未移除。長時間生成、救援、變身後追蹤清單不得持續累積已銷毀物件。
- [x] 21 WindowManager.CreateFireEvent 在缺少 WindowBehaviour 時遞迴重抽。以空窗口清單及全部缺元件的測試場景驗證，不得索引越界或堆疊溢位。

## 待實機驗證或確認規格，尚不算已重現錯誤

- [ ] V1 音樂切換。StartMenu 發送 Music_Play 並設 MusicMenu，關卡設 MusicGameplay 並發送 Amb_Play。檢查發聲物件銷毀、音庫生命週期、Listener、音量及初始化順序。選單停留 30 秒、進關、重載三次，音樂各一層，環境音無重疊。直接進關是否須獨立啟動音樂需確認。
- [ ] V2 Windows 音庫只在 Wwise 專案 GeneratedSoundBanks/Windows，StreamingAssets 目前只有 Mac，WwiseSettings 已啟用建置前複製。先核對 Editor 實際搜尋路徑及 Windows 測試版輸出，不能只憑目錄認定缺音。
- [ ] V3 比對 WDB_MasterSB 內飛行、施法、命中、噴水、火勢、救援事件與遊戲觸發點。逐項測開始、中斷、離場，確認循環音停止且按鈕不重播。
- [ ] V4 Prefabs/UI.prefab 有 120 秒設定，未見正式關卡直接引用，IsGameOver 也未找到呼叫端。確認是否採限時或全窗燒毀結束，再驗證結算、重開、分數與資源重置。未發現明確存檔需求。
- [ ] V5 驗證施法 0.2 秒與 cast.anim 長度 1 秒、近遠潑水 0.5/0.8 秒與循環片段的銜接。測變貓落地、搬運時轉向及快速切換。
- [ ] V6 Unity 6000.2.7f2 重新編譯，清 Console 從 StartMenu 開始跑完整救援流程，再驗 Windows 測試版。記錄錯誤堆疊、音訊結果及各項回歸；未實測前不標完成。

## 第一輪修復與驗收

Unity 6000.2.7f2，獨立副本 Play Mode。01–21 均已修改，方框只標記已覆蓋主要行為的項目，其餘保留待完整回歸。原始清單保留修復前描述。修改前備份在 %LOCALAPPDATA%\Temp\WDBcheck_de6021\before，測試腳本在副本 Assets\Editor，日誌為 menu-test.log 和 test.log。未改原始音樂、套件、備份遊戲或原專案設定。

- 入口測試開啟 StartMenu，呼叫 Play 按鈕綁定的 MainMenu.playGame()，確認玩家與 30 扇窗口。未透過實體滑鼠點擊。
- Wwise 測試使用 -wwiseEnableWithNoGraphics。Music_Play 202194903 從選單延續到關卡，MusicState 由 4082046343 切為 825489254，Amb_Play 2381502256 已啟動。重載 3 次均維持正確事件與狀態。直接進關 13 秒後仍有音樂事件。未實際聽音、測混音或 Windows 成品。
- 女巫控制器 11 個片段各有可解析 Sprite。新增的 9 個姿勢使用既有單張圖。測試 women 名稱進入 CarryWoman、搬運後窗口解除引用、動物不是人類、最後一次變身扣至 0。未逐一目視所有姿勢或實測所有按鍵組合。
- 近距離空水不滅火，遠距離從 3 扣到 1 並熄火。近 1 遠 2 為依滅火強度暫定的消耗。無指定生成點時沿用 AmbulanceMove 從攝影機左側出發，連呼叫 4 次只生成 3 輛。
- 舊 Witch.prefab 已接上新控制器，未試玩舊測試場景。倒數與結算是否屬正式玩法仍待確認。V1–V6 的聽感、全流程及建置驗收仍待完成。
- 逐幀觀察到變身後 catWalk 成立。對同一動物傷員連續呼叫兩次救援只增加 100 分。驗收以腳本調用遊戲方法，未完整測試傷員與車輛碰撞。兩份日誌均未見 C# 編譯錯誤或執行例外。初次匯入有 Wwise 舊 API 警告。

## 第二輪回歸

Unity 6000.2.7f2 副本，從 StartMenu 呼叫 playGame 進入 playerTest。14 項主要案例通過，退出碼 0。加上第一輪 7 項，01–21 主案例已覆蓋，V1–V6 仍保留。勾選僅代表下述測試範圍。重跑使用副本 Assets/Editor/Regression.cs，入口 Regression.Run，參數 -batchmode -wwiseEnableWithNoGraphics，紀錄 %LOCALAPPDATA%\Temp\WDBcheck_de6021\regression.log。

- 05、10、16、17 使用 Unity Input System 虛擬裝置、手動更新輸入及呼叫控制器 Update。空中搬運按住雙鍵 0.65 秒未掉人或加分，近距離長按熄火且水量 3→2，移除滑鼠後長按 Enter 無例外，快速右鍵兩次只耗一次魔法（9→8）。未測實體裝置或所有相鄰窗口與距離邊界。
- 06、07、08、15 使用 women Prefab 驗證 CarryWoman、求救事件 1037869593、落地切換行走、Ground 遮罩。人與動物連擊加混合序列共 2850 分，含魚和狗的放下計分。未逐個實測所有人物動畫。
- 12、13 重燃仍維持原住戶一名，燒毀後再潑水及重抽仍只記一次。
- 18 舊 Witch Prefab 載入及控制器檢查無缺失腳本。19 UI 預製物剩餘時間不足一幀顯示 00:00。20 分批生成、脫離窗口並銷毀 60 個 NPC，該批存活數 0。21 空清單與缺 WindowBehaviour 的物件正常返回。未測舊關卡完整操作或長時間記憶體趨勢。

## 第三輪角色驗收

Unity 6000.2.7f2 測試副本從 StartMenu 的 Play 綁定方法進入 playerTest。Crowd.Run 共 24 個斷言通過，Regression.Run 重跑 14 個通過，兩組都包含舊 Prefab 檢查。23 個遊戲檔案已與測試版逐一比對。備份在 %LOCALAPPDATA%\Temp\WDBcheck_de6021\beforeMovement，副本內含 Assets/Editor/Crowd.cs、crowd.log、regression.log。

- Witch.controller 直接播放 11 個狀態，核對實際 Sprite 及兩個潑水狀態的第二格。施法、搬狗、潑水對齊飛行定位，施法及潑水時鎖定目標方向。飛行、施法與七個搬運姿勢是既有單張圖。狗、魚本體沒有獨立 Animator。
- NPC/animation 的五個控制器修正求救與行走轉場，成年男女及長者更換錯選的吐氣切片。Cat/cat.controller 的跳、落地及行走逐一讀取，跳躍圖片統一為每單位 200 像素。
- 同位置跳下五名居民，檢查腳底高度與地面一致、沒有相互支撐，倒地 8 秒內清除（最後 1 秒淡出）。另外驗證救護車偵測能接走倒地者。貓及五名獲救者經過現場，起步間距、行走圖格、越過畫面邊界及清除均通過。測試利用程式生成與切換狀態，未逐幀人工目視或重新打包。
## 第四輪 Windows 驗收

- Unity 6000.2.7f2。從選單進入 playerTest，按 WASD 飛行，點擊搬運、按住左鍵潑水、右鍵變貓、空白鍵派車。依現有 UI 預製物採用 120 秒，或 30 扇有效窗全燒毀即結算。結算可按 R 重玩，Esc 回選單。
- 修正前 46 個標籤物件只有 30 個可燃燒，全部燒完後第 486 秒仍未結束。修正後確認 30 扇全毀判定成立。15 項流程斷言通過，另有 24 項角色斷言通過，含重複的預製物檢查。
- [窗洞修正前](Docs/Playtest-Windows/beforeWindows.png)、[起火中](Docs/Playtest-Windows/afterWindows3.png)、[熄火後](Docs/Playtest-Windows/sills.png)。同鏡位隨機角色配置，檢查窗框、遮擋、鞋底及火焰。30 位離窗後均解除遮罩。
- [四層樓軌跡逐格播放](Docs/Playtest-Windows/Trajectory/index.html) 請在本機瀏覽器開啟。以測試程式觸發四隻貓起跳、兩名居民與狗和魚缸跌落。每 0.1 秒一格，最後八個角色圖像下緣均為 -4.880。
- Windows x64 正式組建成功，從 ZIP 解壓啟動，Wwise SDK 2023.1.9 啟動成功。音庫載入與喇叭實際播放須分別驗證。未測 Web 版。


## 1.1.1 噴水與 HUD 回歸

在 playerTest 靠近有居民的起火窗，按住左鍵 0.65 秒。舊版先進入搬運，水量仍為 3，火仍在。分開短按與長按後，同一位置按住超過半秒，水量 3 → 2、熄火且居民仍在，放開不再觸發搬運。遠距離指定火窗扣 2，另一窗不受影響，缺水不扣也不熄火。沿用每單位水削減 5 秒火勢的規則。燒毀窗改為焦黑，不能再滅火。Esc 暫停與繼續已用 Input System 測試，未更動原圖。開場說明移至遊戲介紹草稿。

[近距離](Docs/Playtest-Windows/Water/spray.png) · [遠距離](Docs/Playtest-Windows/Water/far.png) · [暫停](Docs/Playtest-Windows/Water/paused.png) · [結算](Docs/Playtest-Windows/Water/roundover.png)。截圖為 Play Mode 相機輸出，含 800×600、960×540 及 1280×540。Windows 非開發版建置成功，獨立正式視窗已確認開場 HUD、短按搬運與系統輸出有訊號，仍待核對玩家實際長按與音效。未發布。

## 1.1.2 候選版　左鍵與火焰回歸

1.1.1 在剩一格水時拒絕遠射，且只接受直接指到正在燃燒的窗洞或碰撞區。Windows 對照測試中，窗戶錨點上方 1.15 單位的長按沒有噴水，剩一格水時遠射也沒反應。對照 main 及 1.0 程式後，恢復半秒長按、每次按住只噴一次、近遠分界 5、最遠 10、瞄準容差 2。先看直接選中的火窗，再看射線經過的火窗，最後找游標附近的火窗。噴空可見水柱，不扣水。命中一扇燃燒窗才扣一格並熄火，取代 1.1.1 的遠射兩格與按火齡削減機制。短按、離窗和放人都不滅火，原有燒毀計時獨立運作。

1. 在有居民的起火窗旁短按左鍵 0.12 秒，按 S 降到地面。[放人後窗仍燃燒](Docs/Playtest-Windows/Water112/drop.png)，水量仍為 3。
2. 指向同一窗錨點上方 1.15 單位，長按左鍵。[空窗命中](Docs/Playtest-Windows/Water112/empty.png) 後剩 2，繼續按住不重扣。[噴空](Docs/Playtest-Windows/Water112/miss.png) 仍剩 2。
3. [直接瞄準有居民的火窗](Docs/Playtest-Windows/Water112/occupied.png)，滅火不搬人。剩 1 格時[遠射](Docs/Playtest-Windows/Water112/far.png) 成功，水量變 0。沒水不能噴，超距離目標仍燃燒。

自動化重跑請用獨立副本，將 [測試程式](Docs/Playtest-Windows/Water112/RunFlow.cs.txt) 複製為 Assets/RunFlow.cs，Unity 6000.2.7f2 建置 Windows x64，執行 BroomPatrol.exe -flow -screen-fullscreen 0 -screen-width 960 -screen-height 540。測試用 Input System 虛擬裝置點選開始、按鍵及移動滑鼠。固定起火、居民、起始站位與水量，關閉隨機生火，不直接呼叫救援或噴水函式。[11 項檢查通過](Docs/Playtest-Windows/Water112/result.txt)，程式退出碼 0。截圖取自相機，不含疊加 HUD。Wwise 混音有訊號，仍待前景實體滑鼠及個別音效驗收。退出日誌另有 ComputeBuffer 回收警告。正式建置排除測試程式。

## 1.1.3 候選版　邊界、救援節奏、補水與視窗

- [舊版座標](Docs/Playtest-Windows/Edge113/EdgeBase.txt) 顯示在半空按 D 到右牆後按 A 可返回，但 D＋S 會穿過地板和右牆間的縫隙，到達 (11.12, -8.54)。此時按 A 仍在畫面下方。舊測試的 ok 只表示能反向，未檢查是否越界。新版延伸碰撞區使四角相接，並為掃帚保留離地距離。沒有改行人地面、移速或按鍵。
- [800×600 測試](Docs/Playtest-Windows/Edge113/EdgeFinal.txt) 從選單進場，按 D 或右箭頭 6.2 秒，放開後按 A 或左箭頭 0.85 秒。四角各暫停並恢復再反向，另測沿地面靠右後左移、變貓後移動、搬運落地與 11 項噴水救援檢查。可看[左上](Docs/Playtest-Windows/Edge113/top-left.png)、[右上](Docs/Playtest-Windows/Edge113/top-right.png)、[左下](Docs/Playtest-Windows/Edge113/bottom-left.png)、[右下](Docs/Playtest-Windows/Edge113/bottom-right.png)。
- 實際設定為每局 120 秒或 30 扇窗全燒毀即結算。原本每秒可能抽到無效窗而跳過，即使無人可救。現在只在無人等待且抽到無效窗時，從可用窗均勻補選，不重開燒毀窗。未新增重生規則。
- 獨立 Windows 測試以相同種子 501–503、8 倍遊戲時間、不救援，經 R 重玩三局。對照組用測試開關還原舊版抽空即返回。[對照組](Docs/Playtest-Windows/Edge113/legacy.txt) 結尾無人秒數 0.50、38.43、8.86。[修正組](Docs/Playtest-Windows/Edge113/fixed.txt) 第 62.08、69.05、72.06 秒全燒毀結算，結尾各約 0.50 秒。這是無操作測試，不能推算玩家平均局長。正式包不含對照開關。
- [原水瓶](Docs/Playtest-Windows/Edge113/before-bottles.png) 與[調整後](Docs/Playtest-Windows/Edge113/bottles.png)。兩種貼圖顯示寬高皆為 0.4309 × 0.5213，大水瓶碰撞尺寸反向補償，維持補水 3 與 1。
- Windows 開啟 Resizable Window，保留內建 Alt+Enter。尚待前景測試標題列最大化、還原及全螢幕切換後的瞄準與 HUD。相機截圖不含疊加 HUD，4:3 上下留邊可見掉落物。兩個早期測試程序輸出結果後退出停滯，已單獨停止。800×600 最終測試正常退出，仍有 ComputeBuffer 回收警告。
- [重跑腳本](Docs/Playtest-Windows/Edge113/RunFlow.cs.txt) 放至隔離副本 Assets/RunFlow.cs，Windows x64 建置後用 -flow -screen-fullscreen 0 -screen-width 800 -screen-height 600。加 -round 跑三局不救援，重跑腳本預設 4 倍速，測量使用遊戲時間。採 Unity Input System 虛擬裝置及固定起火測例，未控制使用者桌面。
- [1280×720](Docs/Playtest-Windows/Edge113/Wide113.txt) 再測通過，沿地面 D 到右牆再按 A，橫座標從 7.27 回到 6.20。[右下角畫面](Docs/Playtest-Windows/Edge113/wide.png)。
