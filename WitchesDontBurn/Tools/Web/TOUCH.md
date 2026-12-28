# Broom Patrol!! · 1.1.4-rc1

This is a combined WebGL player for desktop and landscape touch screens. It uses the same two scenes, music, sound effects, water, rescue and magic rules as 1.1.3. It does not update the public itch.io page.

[Verification report and screenshots / 候選版驗收紀錄與實際畫面](touch-evidence/README.md)

## Playing on a phone

- Rotate to landscape and tap Start Game. Use the corners icon on the title screen to toggle full screen if the browser supports it. The left thumb controls the broom.
- Tap a nearby resident or animal and fly down to drop them off. Rescue range is 3 game units. Water reaches up to 10 units. Hold a burning window for half a second to spray once. Release and hold again for another shot. Only a hit consumes water.
- To avoid accidental switches, select the life ring (rescue only) or the drop (water only), then touch the window. Tap the selected icon to cancel. Rescuing does not put out a fire.
- For each of nine spells, select the black cat and tap an occupied opening anywhere. Only a successful transformation costs magic and clears the selection. The ambulance is a separate button above the dial.
- Use the upper-right pause button and the triangle to resume. Rotate back from portrait and resume before continuing. Replay and home appear after the round ends.
- Desktop keeps WASD / arrow keys, click, hold, right-click, Space, Esc and R.

## 手機橫向操作

- 橫放手機，點「Start Game」進場。瀏覽器支援全螢幕時，標題畫面的右上角可切換顯示模式。左手操縱掃帚，右手可同時操作。
- 直接點 3 個遊戲單位內的居民或動物救上掃帚，往地面飛就會放下。水柱最遠可達 10 個遊戲單位。按住著火的窗戶半秒噴一次水，放開再按可以再噴。只有命中才會扣水。
- 想指定操作時，點圓盤左半的救生圈只救人，或右半的水滴只噴水，再操作窗戶。重點已選的圖示可取消。救人後火不會自動熄滅。
- 每局有 9 次魔法。點黑貓後，點任一有居民或動物的窗戶，不限距離。變貓成功才扣魔法並解除選取。圓盤上方的救護車可直接呼叫。
- 點右上角暫停，點三角形繼續。遊戲中轉成直向會暫停，轉回橫向後請按繼續。重玩與返回主選單只在結算時出現。

## Build and verify

Follow the isolated Web project steps in [README.md](README.md) with a new output directory and a new ZIP name. The staging script includes the touch bridge. BuildItch enables PATROL_TOUCH only for the WebGL build. Use the packer from this same checkout to include the matching control definitions and the existing cat and ambulance sprites. Never use the unprocessed Unity output as the playable ZIP.

For automated checks use Node 22, Chrome, and playwright-core 1.56.1. Set NODE_PATH to the test workspace's node_modules directory. Run from the directory containing Assets. Use a fresh extraction and fresh evidence directories.

```powershell
python Tools/Web/pack_tests.py
node Tools/Web/touch_layout.js "$work/layout"
python -m zipfile -e "$work/Patrol.zip" "$work/site"
node Tools/Web/touch_flow.js "$work/site" "$work/phone" phone
node Tools/Web/touch_flow.js "$work/site" "$work/desktop" desktop
node Tools/Web/touch_flow.js "$work/site" "$work/compact" compact
node Tools/Web/touch_flow.js "$work/site" "$work/tablet" tablet
node Tools/Web/touch_flow.js "$work/site" "$work/limits" limits
```

The layout test uses an earlier gameplay screenshot as a fixed backdrop. The flow test serves only the local extracted build and uses actual browser input events. It captures screenshots and observes Web Audio activity without copying audio or invoking Unity methods. Fire locations are random and residents leave their windows quickly. Inspect the before and after frames, especially when a detection times out.

## Device checks before release

Use a private HTTPS preview with the same embedding permissions as itch.io. Test iPhone Safari and Android Chrome in landscape with the address bar visible and hidden. Check notch and home indicator clearance, the two-finger controls, rotating during a spray, returning from a background tab, menu focus, music after the first gesture, sound effects, memory use and repeat rounds. Verify that the host's own fullscreen control does not intercept the right half of the dial. Keep Mobile Friendly disabled until hardware verification.
