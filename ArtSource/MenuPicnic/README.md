# 奶油手帐 · 主菜单

手帐封面、主按钮、风景明信片和最近存档底图由 journal.cjs 绘制。使用已安装的 Chrome 和 playwright-core 可在仓库根目录重新导出四张双倍分辨率的 PNG 到 `TuanTuanTown/Assets/_Project/Resources/CreamJournal`。

```powershell
npm.cmd install --prefix Logs/HudLab --no-audit --no-fund playwright-core
$env:NODE_PATH = (Resolve-Path Logs/HudLab/node_modules).Path
node ArtSource/MenuPicnic/journal.cjs
```

保留的野餐日图标和装饰由 controls.cjs 绘制。标题与团子插画使用内置 imagegen 生成，保留原始透明通道。游戏内文字与存档摘要由 uGUI 实时绘制。

## 导出与验证

从仓库根目录运行以下 PowerShell 命令可以重新导出控件。脚本只更新矢量绘制的 PNG，保留两幅插画。

```powershell
npm.cmd install --prefix Builds/MenuWork --no-audit --no-fund @resvg/resvg-js@2.6.2
$env:NODE_PATH = (Resolve-Path Builds/MenuWork/node_modules).Path
node ArtSource/MenuPicnic/controls.cjs
```

游戏读取 `TuanTuanTown/Assets/_Project/Art/UI/Resources/MenuPicnic` 中的 PNG。保留 .meta 中的 Alpha Is Transparency、NPOT None 和 Clamp。团结引擎使用图形设备执行 `TuanTuanTown.Editor.S10AutomatedReview.VerifyPicnicMenu` 可检查首次到访、最近存档、读档抽屉、设置和团子互动，截屏保存在 `ReviewCaptures/JournalMenu`。

## 开屏与主菜单

新版插画由 imagegen 参考项目内旧版标题、团子表情贴纸和小镇画面重绘。开屏街景是带面包店、菜摊和喷泉的镇中心，图标、标题和迎宾贴纸使用同一只抱面包的眨眼团子。应用图标为 `Art/UI/AppIcon_Tuanzi.png`，开屏为同目录的 `SplashBg_CreamJournal.png` 和 `SplashLogo_TuanTuanTown.png`。开屏标题与 `Resources/MenuPicnic/Title.png` 保持相同。旧的三维图标烘焙命令会覆盖手绘图标。

迎宾贴纸 `Friends.png` 在 32 秒循环的前 6.5 秒保持可见，随后用 3 秒淡出，28 秒开始返回。点按会触发 1.35 秒的跳跃和爱心。打开存档和设置会暂停镜头及贴纸退场。

## 旧版插画参考

标题沿用草莓与小雏菊贴纸的配色。左下团子的眼距、嘴形与头身轮廓参考了[长草君角色介绍](https://www.atpress.ne.jp/news/253386)，举手踢腿的姿态参考了[长草颜团子日常9微信表情](https://www.behance.net/gallery/78371541/9)。网络参考图不随游戏分发。右下角三个玩球的小伙伴参照项目内的角色表情预览和游戏图标绘制。

右侧场景由 MenuPlayground.cs 驱动，32 秒一轮。从摩天轮推近到三只团子接力顶球，侧向跟随另外两只团子绕圈奔跑，再转回广场全景。打开存档与设置时暂停运镜。场景使用项目中的团子模型、动作和表情。角色与球的位置都由同一时钟计算。

## 旧版插画提示词

### Title.png

输入依次为上一版草莓标题、长草君角色介绍图和微信表情展示图。

Redesign image 1, the transparent Chinese game title sticker for its new name. Exact Chinese lettering in two lines, exactly 7 characters. Top line "呆呆萌萌" (four characters, 呆 is 口 above 木, 萌 is 艹 above 明). Bottom line "团团镇" (three characters, keep unchanged). Match the glossy soft coral pink chunky candy lettering over sunshine yellow, rich cocoa keyline, cream sticker edge, with strawberry, daisy and twinkles from 1. Make the text legible. No other words.
Very important: REPLACE the little white mascot at lower left entirely. Use the beautiful authentic 长草颜团子 styling of the LEFT standing character of image 2 and playful gesture in the top left of image 3. Give the mascot slightly more space at bottom left, 23% of total width, leaning in playfully raising both tiny arms to face, kicking one foot. Big broad round white mochi head, seamless tiny chubby body, thin smooth brown contour, tiny short stem with TWO oval green sprout leaves. Signature face with two solid dark brown small dot eyes very close together and centered in the big expanse of white, a cute little ω-shaped double curve mouth with a tiny round pink tongue hanging down between the curves just like image 2, pale peach oval blush with two white ticks. Simple expressive clean LINE sticker. No nose, ears, sparkly eyes, or chin line across neck. No extra characters. Clean cut-out transparent PNG, wide horizontal 2:1 landscape, fill the frame with even small margins all edges. No clipping, no floor.

### Friends.png

输入依次为原野餐插画、项目里的团子造型参考和表情参考。

Replace the characters in image 1 entirely using the exact character design of images 2 and 3, 长草颜团子. Keep a wide landscape 2.25:1 horizontal transparent die-cut sticker illustration, medium chocolate brown cartoon outline, just a couple of little pink hearts and golden twinkles and two small daisies beside the feet. Three identical classic pure white sprout dolls side by side. All three have a VERY LARGE round white head, tiny SEPARATE torso about 40% width of head directly below, two short little rounded fingerless arms on the torso, two short little legs and feet like reference image 2. All three have the SAME little thin upright green stalk ending in two small fresh green leaves on the top center of their heads. Full body visible on ALL of them. Show them having fun with a red and ivory stripe beach ball between them. Center one jumping up with arms wide, delighted curved ∩∩ eyes, little pink open smiling mouth and blush like reference 2, and two tiny golden eye sparkles. Left one's expression dot eyes, tiny “ω” mouth like image 3 upper left, leaning in to catch the ball. Right one's head tilted, eyes joyfully closed. Match the game character design in reference 2 and 3 closely. No ears, no toes, no fingers, no paws or pads, NO animal features, NO bows or accessories, no flowers on their heads, no clothes, no isolated blob faces. Transparent, no background, no text, isolated sticker, no framing, no cropping. Fill most of the width.
