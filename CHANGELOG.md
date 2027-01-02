# 变更日志（CHANGELOG）

本文档遵循 [Keep a Changelog](https://keepachangelog.com/zh-CN/1.0.0/) 规范，按时间倒序记录《呆呆萌萌团团镇》自 S0 立项以来的全部里程碑、代码模块、美术资产及自动化验收记录。

---

## [v2.0.0] — 国际版 Unity、建筑升级与团子通勤

[v2.0.0 · 建筑焕新与团子通勤](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v2.0.0)

- 跨引擎升级需要先下载本次发布的更新器。新版将团结运行库移入旧版备份，安装 Unity 运行库。
- 工程迁移至 Unity 2022.3.62f3 LTS，移除团结专属包，调整包源与启动画面。旧版工程请用独立目录保留，避免两种编辑器共用缓存。
- 建筑随等级增加室内陈设、店面装饰与工作道具，加入不同造型、动物活动和团子的工位互动。
- 团子记住入住的住宅，下班优先回原住宅。改进门口避让、长途返程和风后恢复，保留旧存档的兼容路径。

## [v1.9.0] — 雨雪小镇与小团镇更新器（2026-12-31）

[正式发布页](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v1.9.0) · [Windows 完整包](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/download/v1.9.0/DaidaimengmengTuanTuanTown-v1.9.0-Win64.zip) · [独立更新器](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/download/v1.9.0/TownUpdater.exe)

### 新增

- 新增飘雪天气，冬季出现概率更高。草地与道路有不同的积雪厚度，融雪后会留下水迹。地面湿度与积雪量随存档保存，旧存档缺少这两项时从零开始。
- 小龙卷风加入随机事件。旋风会卷起落叶，附近空闲的团子可能被吹得打滚，建筑不会受到破坏。
- 小团镇更新器支持检查 GitHub 正式版、校验下载包、备份旧版和替换失败时回滚。开发者可另选源码模式，以 Git 快进方式同步 main 分支。

### 调整与修复

- 雨天的地面逐渐湿润，低洼处形成水洼。雨停后涟漪消失，地面继续干燥。改进雨滴落地回弹、风带、落叶、草叶摆动和云层过渡。
- 修复点击装饰空隙时漏选或误擦道路的问题。普通拆除支持按装饰占地格识别，另增「建造 → 工具 → 移除装饰」，仅移除装饰。清除后同步释放占地与寻路障碍。

### 从 v1.8.0 升级

保存并退出游戏，运行独立更新器，选择包含游戏主程序的文件夹。旧版没有版本标记，首次显示“当前版本未知”时请核对目标版本。游戏程序备份不包含玩家存档，建议升级前另行备份存档。

## [v1.8.0] — 星愿建筑与自由镇民（2026-12-29）

[发布页与 Windows 直玩包](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v1.8.0) · [建筑图鉴、概率与存档转换表](Docs/Market.md)

### 新增

- 三星新增薄荷风车屋、草莓蛋糕屋、蜂巢蜜仓、青瓷茶仓。四星新增星夜天文馆、玫瑰花房、贝壳海运仓、风琴宝库。
- 新增星轨天仪、云端飞艇港、珊瑚水宫。图纸稀有度为五星，建造要求为小镇四星。图纸可重复使用，每次建造仍需材料。
- 自由镇民可结伴传球、在长椅聊天、荡秋千、坐过山车和摩天轮。食品店区分制作员和售货员，顾客可外带或坐下用餐。住宅新增上床、躺下和起床动作。

### 调整与兼容

- 智能排班和一键排班默认预留约两成常住镇民。自定义人数随存档保存，常规补位保留已有岗位。「调至目标」允许重新分配已有岗位。
- 放缓物资生产节奏。星愿邮局单抽改为 6666 金币，十连 66660 金币。五星基础概率 1.25%，第 60 抽起逐抽增加 1 个百分点，最迟第 80 抽获得五星。四星综合概率约 10%。
- 服装退出奖池。旧档已收藏的六款服装按同稀有度一对一转换成图纸，保留装饰和保底计数。跨档使用模板时，目标小镇需先解锁相应图纸。

## [v1.7.0] — 松果回收站与星愿衣橱（2026-12-28）

- 二星新增松木加工厂和松果回收站。建材加工坊能单独加工木板或石砖，精致工艺厂能单独生产彩绘玻璃。各厂可独立切换产线。
- 二至五星商队新增四种石砖订单。回收站可把 17 种库存物品换成金币，每升一级回收价增加 10%。
- 在「建造 → 工具 → 星愿邮局」用游戏金币抽取六件团子衣服和十八款小镇装饰。单抽 50 金币，十连 500 金币，流星送信和拆信动画可跳过。
- 从团子换装屋打开「星愿衣橱」，为选中的团子穿衣。已有的装饰仍可直接使用。

新版沿用原存档位置，可打开 v1.5.0 和 v1.6.0 存档。建议先备份或另存到空槽，含新版物品的存档请用 v1.7.0 或更新版本打开。

---

## [v1.6.0] — 建筑模板与自由奇观（2026-12-28）

- 在「建造 → 工具 → 建筑模板」框选街区，保存后可跨存档复用。
- 四星奇观不限数量，同款也可重复建造。点击「查看奇观」或「下一座」切换，每座独立施工，任意一座竣工即可完成升星目标。
- 排班按建筑类型分组，可多选星级筛选。双击分组展开，单独调整每座建筑的岗位。装饰栏增加分类。
- 定点观看时按 V 切换机位，按 Esc 退出。改善室内遮挡和伐木场穿模，修复部分栏杆、路灯难以拆除的问题。

新版可读取旧存档。建议先备份或另存到空槽，含多座奇观的存档需用新版打开。

---

## [v1.5.0] — 奇观与新街坊（2026-12-28）

[下载 Windows 版](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v1.5.0) · [建造材料与升级收益](Docs/Festival.md)

### 新增

- 三星新增莓果圆屋、松露山舍、双筒谷仓和红砖货栈。四星新增珍珠灯塔公寓、紫藤庭院、蜂蜜树屋、云帆空港仓和水晶穹顶库。同星级任一住宅均可满足对应的升星住宅目标。
- 新增糖霜过山车、星光旋转木马和云朵城堡。每镇限建一座奇观，四种选择均可分三阶段建成并开启烟花庆典。已有摩天轮的存档保留原进度。
- 新增松果伐木节、彩石寻宝日、筑巢接力赛、月光炖汤会、彩窗艺术周和草莓交换会。每轮打乱 24 种事件的顺序。
- 团子会一起玩镜子跳、接唱、交换心愿和比赛跳高，双人互动增至 9 种。

### 调整

- 蘑菇小木屋、奶油公寓、花园别墅和团子仓库保留一级外观，从二级开始逐步扩建侧塔和后翼。
- 生产系统每次更新按建筑汇总一次工人分配，减少逐栋遍历全镇团子的开销。气泡显示在同一帧内复用主相机查询结果。

---

## [v1.4.1] — 团子声音调整（2026-12-28）

- 小团子说话时只显示文字气泡，保留表情与动作。移除了团子配音和设置里的“团子拟声”开关。
- 保留背景音乐、环境声、抓取和落地等操作音效。旧存档无需调整声音设置。

## [v1.4.0] — 团子日常与小镇交互更新（2026-12-27）

### 新玩法与操作

- 新开小镇和招募居民时会从上千种昵称组合中选名。换装面板支持输入最多 12 个字的昵称，随存档保存。
- 第一视角按 **← / →** 切换团子，按 **J** 或点击「换职业」调往有空岗的其他职业。
- 解锁智能排班后，可在「居民排班」面板切回手动安排。
- 在摩天轮奇观面板内双击阶段说明、进度条或材料清单，就能投入建材推进一个阶段。保留原有按钮和材料检查，连续点击不会重复扣费。

### 团子日常与修复

- 团子进屋上床后才开始恢复体力。用餐时会拿起食物、举到嘴边咀嚼，柜台满座时可以到店外用餐。
- 放慢团子说话的节奏，降低音高，调整元音和语调。
- 拆除时按模型表面判断目标，减少误拆旁边建筑的情况。抓取操作保持原样。
- 修复手作杂货坊外开门卡住的问题。团子在路面交界处停滞时会尝试恢复移动并重新寻路。

---

## [v1.3.0] — 贝贝专属精修版：视觉穿帮根治、专属彩蛋与手绘光标、防丢档体验与智能街区规划（2026-12-26）

### Added
- **贝贝专属仪式感与彩蛋**：左上角小镇名片升级为「贝贝的团团镇」；新开存档默认落在温暖的「樱花暖春岛」，广场迎宾团子自动定制为樱花粉＋头顶小草莓的「小贝贝」与奶油黄四叶草伙伴；开镇第一则日记与切场加载语全面暖心定制；右下角与主菜单同步开放随时一键放烟花（1★ 起即可燃放）。
- **手绘小肉垫双态光标**：新增 48×48 奶油手绘小手光标（`Cursor_HandOpen.png` / `Cursor_HandGrab.png`），悬停与抓起团子时实时切换形态，并纳入构建流水线自动导入。
- **智能街区自动规划升级**：完善邻里街区布局规划、预览叠加层与一键铺路造景流程（`TownUrbanPlanner.Neighborhood*`、`NeighborhoodOverlay`、`TownS7Hud.Neighborhood`）以及奶油手帐启动闪屏与相册网格详情页。
- **防误操作与防丢档保护**：返回主菜单、点击退出与直接关闭窗口均自动静默保底存档；轮转自动存档启动时自动定位最旧槽位避免覆盖最新进度；建筑检视「拆除」新增 3 秒内二次确认；委托完成后在右上角菜单与「委托」项显示珊瑚小红点；独立播放器默认启用原生分辨率无边框全屏与单实例防双开。

### Fixed
- **视觉穿帮全面根治**：四季花瓣/雪花/枫叶/萤火虫改用程序化柔和透明贴图与 `Sprites/Default`，彻底消除冬日白方块穿帮；建筑协同光弧升级为半透明暖金→薄荷柔光带并抬高端点避开屋檐穿插；柔和化广场青白格纹瓷砖并提高 Pack4 剖面屋顶通透度；提升 5 种糖果淡染色辨识度；修补桌面图标 `AppIcon_Tuanzi.png` 透明破洞；修正 3 层麻薯叠叠乐戴帽垂直间距与 24 秒自动散开，以及排球弹弹乐越界/收尾问题。
- **换装持久、设置生效与交互细节**：新增 `PreferCustomPlant` 持久化字段，换上的头顶植物读档或换岗不再被职业帽顶掉；修复 `TownGraphicsSettingsApplier` 中 SSAO 与柔光（Bloom）开关底层反射路径并新增 `link.xml` 防裁剪；修复设置弹窗关闭态按钮视觉不可见与帧率切换未关 VSync 问题；切后台自动静音且暂停时不发拟声；第一视角卡片不再 5 秒自动折叠并补充「按住鼠标右键拖动环顾」提示，明信片打卡临时关闭 UI Overlay 相机防止成就横幅印入照片；全屏弹窗期间拦截 `B`/`H`/`Home`/`Ctrl+Z`/`Space`/`E` 与世界输入；修复撤回/重做可能误删已升级建筑与卡栈问题；修复第 5 步新手引导藏起目标卡及重看引导跳过第 1 步问题。

### Verified
- `GameplayDepthAudit` **6/6 PASS**（0 Error · 0 缺字）、`CommercialPolishAudit` **8/8 PASS**（0 Error）、`S10AutomatedReview` **全项 PASS**（0 Error · 100 团子压力 **190.3 FPS**）；
- 实机截图全量直审通过；Windows 64 位独立成品 `Builds/Daidaimengmeng_Win64/呆呆萌萌团团镇.exe`（`bundleVersion: 1.3.0`）实机冒烟 0 报错通过。

---

## [v1.2.0] — 奶油手帐焕新、20 项科研与新区自动规划、商业化精修与四大玩法纵深（2026-12-22）

详见[完整版本说明](Docs/Update_2026-12-22_v1.2.0.md) · [玩法纵深验收报告](ReviewCaptures/GameplayDepth/GAMEPLAY_DEPTH_REPORT.md) · [商业化精修验收报告](ReviewCaptures/CommercialPolish/COMMERCIAL_POLISH_REPORT.md) · [新区规划与科研规划文档](Docs/TownPlanning_2026-12-21.md)。

### Added
- **奶油手帐 UI 与第一视角全面升级**：奶油手帐风格主菜单与游戏 HUD 全面焕新；第一视角底栏新增「挥手比心（`Space`）/ 助威加速（`E`）/ 打卡拍照·入相册」三键，配套彩色即时反馈条、飘升 2D 爱心/金星/相机图标、镜头前 `1.55m` 3D 粒子、全屏暖白快门闪光与真实快门音效、相册按钮张数角标；新增专属相册图标（主菜单画框 `album.png` + 相册弹窗叠片拍立得 `art_album.png`，与拍照相机图标清晰区分）。
- **新区一键规划与 20 项团子研究院科技树**（详见 [`Docs/TownPlanning_2026-12-21.md`](Docs/TownPlanning_2026-12-21.md)）：主界面与建造栏「自动建造」入口、施工清单与分片区「一键规划 / 一键建造」、四大领域（交通物流 / 田园农牧 / 工坊制造 / 居民生活）各 5 项共 **20 项科技树**；新增三星建筑「莓果甜点屋」与「彩釉窑坊」（复用面包房 / 建材加工坊外观变体，独立编号、造价与生产规则）；自动化管理三开关（自动配送 / 智能排班 / 值班广播）与果香烘焙、节能窑炉、手作模具、鲜奶调配、便当工艺等进阶配方；配套二星→五星升星目标（累计科技 4 / 9 / 15 项、覆盖 2 / 3 / 4 领域、关键研究手作模具 / 精密装配）。
- **4 大玩法纵深与情感留存体系**（详见 [`ReviewCaptures/GameplayDepth/GAMEPLAY_DEPTH_REPORT.md`](ReviewCaptures/GameplayDepth/GAMEPLAY_DEPTH_REPORT.md)）：
  - **内容厚度 3~5 倍扩充**：12 组建筑邻接协同（下午茶黄金商圈、治愈宜居社区、田园鲜送链等）与金色/薄荷色发光协同弧线、检视面板协同徽章与首次激活 Toast；随机事件 5 → **18 种**（新增 13 项：丰收集市、流星雨许愿夜、奶茶买一送一、大风放风筝日、美食评论家微服私访、团子拔河赛、樱花飘雪、金色暖阳、深夜面包炉、盲盒狂欢、温泉免费日、萤火虫之夜、麻薯排球赛）；春/夏/秋/冬四季循环与 4 大节庆日（樱花春游节 / 夏日刨冰祭 / 秋收面包节 / 冬日暖汤夜）；成就墙 12 → **32 项**。
  - **团子灵魂与社交叙事**：10 种持久化个性词条（吃货 / 卷王 / 社恐 / 夜猫子 / 大力士 / 摸鱼高手 / 爱美达人 / 话痨 / 甜品控 / 开心果，真实驱动效率与拟声偏移）；5 类双人自主社交微互动（结伴喝奶茶/咖啡、广场糖果球拍球、互相投喂、围观鼓掌助威、个性冲突拌嘴后贴贴和好，零拉伸零穿模）；12 项镇民趣事委托与奶油手账风小镇日记（自动记录暖心/搞笑大事件，最多 80 条）。
  - **无情大手深度玩法化**：犯困/罢工团子特投咖啡馆与温泉（双倍恢复 + 提神闪电 / 温泉蒸汽泡特效）、大风天半空精准救援（连击高光 + 心情回满）、`3~5` 层麻薯叠叠乐（记录历史最高层数，零穿模零物理炸飞）与广场排球弹弹乐。
  - **第一视角轻量互动翻倍**：挥手比心（附近团子停步转身比心回应）、工位节奏助威（生产周期 `+30%` 进度）、团团视角打卡明信片与可翻页小镇相册（带日期/团子名/地点标签）。

### Changed
- **8 项商业化体验精修**（详见 [`ReviewCaptures/CommercialPolish/COMMERCIAL_POLISH_REPORT.md`](ReviewCaptures/CommercialPolish/COMMERCIAL_POLISH_REPORT.md)）：
  - **角色拟声配音**：10 组程序化暖声共振峰音素合成「叽叽咕咕」语调（疑问上扬 / 困倦下行 / 惊慌高频 / 眩晕颤动 / 嘟嘴顿挫 / 干活节拍等），零外部音频膨胀、零爆音，3 通道语音池全路由 `AudioMixer`，含距离衰减、`26m` 裁切、防刷屏冷却与设置面板独立开关。
  - **气泡语料扩库与防刷屏去重**：扩充至 **268 条不重复**中文萌趣语料（覆盖全部 18 种职业与 13 类状态），18 秒全局台词冷却、严格零同屏重复、常规气泡同屏上限 5 条、超过 `28m` 自动裁切。
  - **Pack4 室内微材质与护墙板光影精修**：本地着色器关键字仅为 Pack4 室内启用木纹拼缝 / 砖石勾缝 / 金属拉丝 / 陶瓷釉面 / 编织纹微细节与暖色反弹光、落地接触 AO；剖切内墙升级竖条护墙板、踢脚线与灰泥质感；Pack1–3 零改动、零额外 GPU 指令开销。
  - **建造/交互 Juice 特效**：36 粒子零 GC 共享材质对象池（URP Unlit 透明柔光），覆盖建筑落成/升级/拆除、装饰放置与团子重落地尘土星光爆裂。
  - **40 步建造撤销 / 重做**：建筑放置（100% 无损经济全额退款与重扣）、铺路/拆路（自动刷新四邻拼接与 NavMesh）、装饰放置与地表笔刷，支持 `Ctrl+Z` / `Ctrl+Y` / `Ctrl+Shift+Z` 与左下角纯净中文「撤销 / 重做」快捷胶囊。
  - **自动存档升级**：保留 `quicksave` 兼容，升级 `autosave_1..3` 3 槽环形轮转写入（独立 SHA-256 校验、完整 v4 状态），新增星级提升 / 区域解锁 / 奇观推进里程碑自动保存（15s 防抖）。
  - **4 档画质预设实时生效**：省电·低 / 流畅·中 / 精致·高 / 极致·超高 4 档持久化预设 + `SSAO` / 柔光 / 垂直同步 / 团子拟声独立开关，实时驱动 URP 渲染缩放、MSAA、阴影距离/级联与相机后处理，严格隔离 `UI Overlay Camera`。
  - **多分辨率与 21:9 超宽屏适配**：新增 `3840×2160 (4K)` 与 `2560×1080 (21:9)` 分辨率预设，HUD 精确适配超宽屏，设置与图鉴弹窗动态视口防裁切缩放，实机采集 5 档分辨率零重叠、零裁切。

### Fixed
- **大风半空救援提示覆盖竞态修复**（`TuanziSpecialPlayController`）：「空中救援成功！连击×N!」高光提示不再被普通抓取气泡覆盖，保证救援高光完整呈现并正确记入小镇日记与成就。

### Verified
- **13/13 自动化回归全绿（全部 `EXIT=0` · `0 Error` · `0 缺字`）**：
  - `GameplayDepthAudit` **6/6 PASS**（15/15 实机截图全部肉眼复查通过）；
  - `CommercialPolishAudit` **8/8 PASS**（拟声 / 268 语料与去重 / Pack4 质感 / Juice+UndoRedo / 轮转存档 / 4 档画质 / 5 档分辨率截图）；
  - `S10AutomatedReview` **12/12 PASS · 0 缺字警告 · 100 团子压力 `195.1 ~ 211.2 FPS`**（≥ 60 FPS）；
  - `DoorFlow` 门流专项 **6/6 PASS**（隔空开门零拉伸零穿墙）；
  - `AuditDynamicIndoorInterference` **22/22 栋建筑 · 56/56 工位（室内 32 + 室外 24）· 0 命中**；
  - `S1 / S2 / S4 / S5 / S6 / S7 / S8 / S9` 全部只读回归 **`EXIT=0`**。
- **Win64 Release `.exe`（`v1.2.0`）打包冒烟 0 Error**：`S10BuildPipeline.BuildWindowsRelease` 输出 `Builds/Daidaimengmeng_Win64/呆呆萌萌团团镇.exe`（`bundleVersion: 1.2.0`），实机启动冒烟 0 报错通过。

---

## [v1.1.0] — 超大地图与五分区村落、Pack4 室内与半透明屋顶、20 套职业专属动作与 6 种个性步态（2026-12-14）

### Added
- **超大四级地图与真实五分区村落群**：初始 1 级建造区扩展至 `64×56` 格（`128m × 112m`），满级总地图扩展至 `148×124` 格（`296m × 248m`），兼容旧版 `68×56` 与 `108×92` 存档自动居中迁移；默认开局与随机新局同步重构为 19 栋建筑·五分区真实村落（中心广场、西侧民居村落、东侧 5 店商业街、南侧农田果园、北侧工坊天文台）与 `780m` 远景山谷（三段瀑布、蜿蜒河流、3 座木桥、远景风车村落、晴朗蓝天与满月银河星空）。
- **新增 Pack4 室内与地标资产库 + 三 Pass 柔雾半透明屋顶**：在不改动原有 532 个 Pack1–3 预制件与 3 张共享材质的前提下，新增 19 套精致建筑内景预制件与 6 座村落地标（注册于 `Resources/Pack4InteriorRegistry.asset`）；新增 `TuanTuanTown/CutawayShell` 三 Pass 半透明屋顶着色器，远景保持 100% 实心屋顶，视角放低或拉近时屋顶平滑转为无重影磨砂半透明（不再消失），清晰呈现室内工位与家具。
- **团子真正入室工位作业与 3D 零穿模保障**：新增 `M0_Core.ITownBuildingInterior` 解耦契约与 `TuanziAIController.IndoorWork` 三段式无障碍入室寻路（`正门门槛 → 室内通道点 → 专属工位`），全量 19 栋建筑 37 个工位通过 3D 三角面-圆柱体防穿模审计（0 穿模）。
- **20 套职业/工位专属动作 & 6 种个性化走路姿势与非统一速度**：细分农民挥镰收割、果园采摘、牧场挤奶喂草、杂货铺理货摆货、仓库搬箱堆叠与清册盘点、面包炉推铲烘焙、案台揉面、食堂颠锅、咖啡手冲拉花、奶茶摇摇杯、伐木锯木、采石挥镐、工艺打磨、科研观星、抓娃娃机微操等 20 套动作；为团子引入 6 种性格步态（`BouncyHop / WaddleDuck / BriskHustle / LeisureStroll / MarchProud / TiptoeSneak`）与 `0.80× ~ 1.24×` 差异化个体步速。
- **GitHub Release 附带免安装可直玩包**：除源码压缩包外，同步打包提供 Windows 64 位绿色免安装直玩压缩包（解压双击 `呆呆萌萌团团镇.exe` 即可游玩）。

### Verified
- `S10AutomatedReview.CaptureWorldUpgradeShowcase`：20/20 职业动作、22/22 工位映射、6/6 走路步态、19 栋建筑 37 工位 **0 穿模**、11 张实机验收截图全部通过；
- `S10`（224.3 FPS）、`S9`（256.3 FPS）、`ReviewSurfaces`、`VerifyPicnicMenu` 全部 **0 Error**；
- `S10BuildPipeline.BuildWindowsRelease` 打包 0 Error，输出独立可执行文件 `呆呆萌萌团团镇.exe`。

---

## [v1.0.10] — 地表自然过渡、光照调优、野餐主菜单与新音频（2026-12-13）

详见[更新说明、实机对比与复查方法](Docs/Update_2026-12-13.md)。

### 造景与光影

- 修复苔藓与草地交界的网格台阶、重复色斑和地图边缘的硬切线。按周围地表的覆盖量混合自然材质，沿斜向连接单格泥路和水道。
- 更新 12 种地表与 10 种道路的材质表现。石板有斜边，耕地、积雪、沙地和苔藓有实际起伏。铺路压平路基，拆路恢复原地形。
- 提亮日景并减轻暗角。调整木板、砖面、石头的反光与接触阴影，增加草叶踩压、雨天湿痕、岸边泡沫及脚步涟漪。

### 菜单与声音

- 游戏更名为《呆呆萌萌团团镇》。Windows 下新存档目录尚未建立时沿用旧目录。
- [草莓野餐主菜单](ReviewCaptures/MenuPicnic/07_Volley.png)增加团子顶球、追逐和挥手的循环演出。打开读档或设置时暂停运镜。
- [三首新曲和 12 条短音效](ArtSource/Audio/README.md)随游戏提供，降低鸟鸣频率，合并同一帧的自动收益提示。

### 回归检查

- [地表交界对比](ReviewCaptures/地表交界对比.html)覆盖地图边缘、狭窄岸线、正反斜向涂刷以及 66 种地表配对。新增 60 个画面采样点，检查泥路与水道的接头。

---

## [v1.0.9] — 全界面 UI 排版重构、行内资源图标、小团子游戏头像、气泡居中防溢出与工作团子可拖动全面打磨（2026-12-11）

### Fixed
- **小团子 3D 对话气泡精准居中与超长文案防溢出**（[`TuanziMoodBubble3D.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs) / [`TuanTuan_SpeechBubble.shader`](TuanTuanTown/Assets/_Project/Art/Shaders/TuanTuan_SpeechBubble.shader)）：按 `TuanTuan_SpeechBubble.shader` 真实胶囊中心（`uv.y = 0.56`）与字体 `CharacterInfo` 墨迹中点动态补偿文字纵坐标；将最大气泡宽度放宽至 `3.95`、移除 `0.78` 最小缩放硬下限并严格按胶囊有效内宽自适应缩放图标与文本，彻底根治 19 字及以上事件提示（如神秘旅人）超出气泡边框的问题。
- **快乐爱心与鲜草莓图标上下颠倒修复**（[`CozyUiTheme.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/CozyUiTheme.cs) / [`TuanTuanThumbnailBaker.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/TuanTuanThumbnailBaker.cs) / [`Icon_Res_HappyHeart.png`](TuanTuanTown/Assets/_Project/Art/UI/Icons/Icon_Res_HappyHeart.png) / [`Icon_Res_Strawberry.png`](TuanTuanTown/Assets/_Project/Art/UI/Icons/Icon_Res_Strawberry.png)）：修正 `Heart()` SDF 在 y-down 画布空间漏翻转的问题并重新烘焙图标资产。
- **建造栏资源消耗排版与间距统一**（[`TownS7Hud.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S7/TownS7Hud.cs)）：重构卡片资源费用区为 1~2 项单行等距、3~4 项 2×2 齐整双列、5 项奇观 2+3 均衡双行排版。
- **左侧抽屉定位与平滑滑入动效**（[`TownS7Hud.Panels.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S7/TownS7Hud.Panels.cs) / [`TownS8HudOverlay.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S8/TownS8HudOverlay.cs) / [`TownS9HudOverlay.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S9/TownS9HudOverlay.cs)）：统一定位于「摩天轮 0/3」下方与底部建造栏上方之间，替换为无过冲、无高度跳变的 `EaseOutQuart` 滑入淡出动效。
- **滚动栏边缘防抽搐、精简建筑面板与工作团子可拖动**（[`CozyHudWidgets.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/CozyHudWidgets.cs) / [`GodHandGrabber.cs`](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GodHandGrabber.cs) / [`GridBuildingController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs) / [`TownCameraController.cs`](TuanTuanTown/Assets/_Project/Scripts/M1_Camera/TownCameraController.cs)）：引入 `CozyScrollRect` 消除边界抽搐；移除建筑检视多余标题并右对齐；抓手与点选射线穿透建筑碰撞箱，工作中的团子可直接抓起拖动。

### Changed
- **8 套差异化 3D 工作动作与随机萌名/头顶植物恢复**（[`TuanziWorkMotionDriver.cs`](TuanTuanTown/Assets/_Project/Scripts/M2_TuanziVisual/TuanziWorkMotionDriver.cs) / [`TuanziVisualFacade.cs`](TuanTuanTown/Assets/_Project/Scripts/M2_TuanziVisual/TuanziVisualFacade.cs) / [`TuanziAIController.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs) / [`TuanziCustomizePanel.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/TuanziCustomizePanel.cs) / [`TownS7Controller.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S7/TownS7Controller.cs)）：
  - 新增 `TuanziWorkMotionDriver` 程序化骨骼动作层，按建筑与职业自动分配 **8 套风格迥异的工作动作**（`挥锤敲打`、`揉面翻炒`、`弯腰采收`、`摇摇奶茶`、`精细雕琢`、`挥手招揽`、`灵感科研`、`欢呼蹦跳`），附带同岗随机错相与长时工作穿插的伸懒腰/骄傲点头小动作，被抓起时瞬间零延迟切回惊恐挣扎；
  - 「随机萌名」与新团子招募词库升级为 20 种可爱修饰词（含高权重 `呆呆 / 笨笨 / 傻傻 / 唐唐`）× 24 种点心词根组合；
  - 换装屋再次点击已选头顶植物（如 `嫩芽`）可直接恢复职业默认装扮与职业帽。
- **「总览排班」面板全面重构**（[`TownS7Hud.Panels.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S7/TownS7Hud.Panels.cs)）：
  - 顶部升级为醒目 KPI 胶囊栏（`岗位 X/Y` + 有空闲时亮蜂蜜色 `待分配 N 只` / 满编时薄荷绿 `全员在岗` + `一键智能排班`）；
  - 拆分为 `岗位排班` / `设施建筑` / `全部员工` 三栏视图：`岗位排班` 仅列真实生产/零售岗位并按「缺原料 → 空岗待派人 → 未满编 → 满编 → 镇长广场」智能置顶，每卡包含状态色条、3D 建筑缩略图、单状态徽章、带行内资源图标的配方/缺料说明及整合进度条的 `[− 1/3 +]` 步进胶囊；
  - `设施建筑` 清晰展示住宅/仓库/研究院/奇观设施加成（`人口上限 +4`、`仓容 +60`、`科研设施`），移除无意义 `0 在岗` 与 `- / +` 按钮；
  - `全部员工` 置顶空闲团子并展示头像、状态徽章、岗位与 `饱 / 体 / 心` 三条独立彩色进度条；点击任意卡片均可平滑定位相机。
- **全游戏统一行内 Emoji/图标规范与「团子换装与起名屋」净化**（[`CozyUiTheme.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/CozyUiTheme.cs) / [`CozyUiIconSetSO.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/CozyUiIconSetSO.cs) / [`TuanTuanThumbnailBaker.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/TuanTuanThumbnailBaker.cs) / [`TuanziCustomizePanel.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/TuanziCustomizePanel.cs) / [`CozyResourceSpriteAsset.asset`](TuanTuanTown/Assets/_Project/Art/UI/CozyResourceSpriteAsset.asset)）：
  - 将行内图集升级为 384×320 **30 种统一图标**（19 种资源 + `饱食/体力/心情` 3 项状态 + `嫩芽/四叶草/小雏菊/蘑菇/草莓/向日葵` 6 种头顶植物 + `晴/太阳小雨/顽皮大风` 3 种天气），全界面文字后自动规范附加对应图标并带 `<nobr>` 防换行拆分，严格屏蔽建筑名与染色名误匹配；
  - 净化玩家界面测试/开发用语（移除「自动存入 JSON 存档」），删去换装屋多余的「改名」按钮并加宽输入框，支持点击文本框直接编辑、实时预览与自动保存；同步给总览排班「全部员工」的 `饱/体/心` 指标加上一致的行内图标。
- **游戏应用/窗口图标更换为小团子头像**（[`AppIcon_Tuanzi.png`](TuanTuanTown/Assets/_Project/Art/UI/AppIcon_Tuanzi.png) / [`ProjectSettings.asset`](TuanTuanTown/ProjectSettings/ProjectSettings.asset)）：从 `PF_Tuanzi_Base.prefab` 3D 实景渲染开心笑脸与顶芽特写，合成 512×512 暖色圆角木框头像并绑定至 Default 与 Standalone Windows 图标。
- **全界面移除 `1/2` 翻页，升级为滚轮/拖拽滚动栏**（[`TownS7Hud.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S7/TownS7Hud.cs) / [`EncyclopediaAchievementPanel.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/EncyclopediaAchievementPanel.cs)）与 **仓库悬停资源百科提示**。

### Verified
- [`S10AutomatedReview.UiPolish.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S10AutomatedReview.UiPolish.cs) 11 张 1280×720 URP 实机截图与专项断言全通过；
- `S5` / `S7` / `S10` 全量回归 **ALL CHECKS PASSED（0 Error）**；
- Win64 独立包 `Builds/TuanTuanTown_Win64/TuanTuanTown.exe` 重打包 0 Error，独立运行 7 秒冒烟测试 0 异常。

---

## [v1.0.8] — 暂停菜单竖排操作栏、存/读档分离与左侧果冻弹出抽屉（2026-12-11）

### Changed
- **暂停与设置弹窗改为左右双栏与竖排操作区**（[`PauseSettingsModal.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/PauseSettingsModal.cs)）：左侧保留音频、画面与窗口、自动存档三张设置卡片；右侧新增「菜单操作」竖向果冻按钮栏，依次排列 `继续游玩`、`保存游戏`、`读取存档`、分割线、`返回主菜单`、`退出游戏`。
- **存档管理彻底拆分为「保存游戏」与「读取存档」两套独立面板**（[`TownS7Hud.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S7/TownS7Hud.cs) / [`TownS7Hud.Panels.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S7/TownS7Hud.Panels.cs) / [`TownS10HudOverlay.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/TownS10HudOverlay.cs)）：
  - **保存游戏（`Panel.Saves`）**：槽位卡片仅展示 `保存到此槽 / 覆盖保存` 与 `删除`；
  - **读取存档（`Panel.Load`）**：槽位卡片展示 `读取存档`、`删除`（存在备份时展示 `恢复备份`）；
  - 两个界面均保留二次点击 `确认删除` 防误删保护；右侧快捷栏同步拆分为 `换装 / 图鉴 / 拍照 / 存档 / 读档` 五键。
- **左侧抽屉横向果冻弹性滑出动画**（[`TownS7Hud.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S7/TownS7Hud.cs) / [`TownReleaseController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/TownReleaseController.cs)）：`仓库 / 目标 / 订单 / 排班 / 保存游戏 / 读取存档 / 沙盒` 全部统一锚定左侧，打开与关闭时从屏幕左边缘以欠阻尼果冻弹簧动画滑入/收回并伴随轻微横向挤压形变，支持 `Esc` 一键收起。

### Fixed
- **收益飘字遮挡面板问题**：将浮动反馈层 `_feedbackLayer` 移至抽屉面板层之下，收益飘字不再压在已打开的存/读档或经营面板之上。

### Verified
- `S7_Verify` 通过，`S10_BuildAndVerify` **12/12 PASS（0 Error）**，100 团子压测 **271.2 FPS**，Win64 独立包重打包并通过 8s 无报错实机冒烟。

---

## [v1.0.7] — 小团子对话气泡字号放大与宽度自适应（2026-12-10）

### Fixed
- **气泡文字比例失衡修复**（[`TuanziMoodBubble3D.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs)）：将气泡内文字放大约 2.2 倍（`BubbleFontSize = 56`，`TextCharacterSize = 0.037f`），并实现 `ApplyDynamicBubbleLayout` 动态测宽与 SDF `_Aspect` 宽长比拟合，使不同长度的对话文案都能紧凑居中填满胶囊气泡。

### Verified
- `S5` / `S10` 自动化截图复检与 Win64 独立包实机冒烟通过。

---

## [v1.0.6] — 最高帧率上限调节、不穿模气泡与治愈系收益胶囊飘字（2026-12-10）

### Added
- **最高帧率上限设置**（[`TownAudioSettings.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/TownAudioSettings.cs) / [`PauseSettingsModal.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/PauseSettingsModal.cs)）：在设置面板「画面与窗口」新增帧率上限切换（`30 / 60 / 90 / 120 FPS / 无限制`，默认 `60 FPS`），启动场景前自动应用并持久化至 `PlayerPrefs`。

### Changed
- **小团子 3D 对话气泡防穿模与远景缩放**（[`TuanziMoodBubble3D.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs)）：抬高锚点并沿相机平面向上/向前偏移，消除任意视角下气泡与团子帽子/头顶植物穿模；根据相机距离平滑放大（近景 `1.0×` 至俯瞰最高 `2.75×`）。
- **低频聚合「图标 + 数值」治愈收益飘字**（[`TownS7Hud.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S7/TownS7Hud.cs)）：移除杂乱重复的褐色纯文字刷屏，改为按建筑 5 秒聚合 + 0.55 秒合批的奶油圆角胶囊（清晰资源图标 + 彩色加号数值），采用分辨率无关的 `WorldToViewportPoint` 投影、屏幕边缘防裁切与防重叠错位排布。

### Verified
- `S10_BuildAndVerify` **12/12 PASS**，Win64 独立包实机冒烟通过。

---

## [v1.0.5] — 设置面板新增可配置自动存档（2026-12-10）

### Added
- **自动存档开关与时间间隔配置**（[`TownAudioSettings.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/TownAudioSettings.cs) / [`PauseSettingsModal.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/PauseSettingsModal.cs) / [`TownReleaseController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/TownReleaseController.cs)）：
  - 支持开启/关闭自动存档（默认开启）与调节间隔（`1 / 3 / 5 / 10 分钟`，默认 `3 分钟`），并展示当前状态提示；
  - 自动存档固定写入独立快速存档槽 `quicksave`，绝不覆盖玩家手动存档槽 `slot_1 ~ slot_3`；
  - 在暂停、拍照、建造放置或抓取团子期间自动顺延触发，避免打断游玩节奏或写入半成品状态。

### Verified
- `S10_BuildAndVerify` 自动存档定时触发与持久化校验通过。

---

## [v1.0.4] — 欢快主菜单配乐 & 每次新游戏随机生成地图（2026-12-10）

### Added
- **过程化随机地图与城镇生成器**（[`TownUrbanPlanner.RandomMap.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/TownUrbanPlanner.RandomMap.cs) / [`PolishContracts.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/PolishContracts.cs) / [`MainMenuController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/MainMenuController.cs) / [`TownReleaseController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/TownReleaseController.cs)）：
  - 内置 5 套全图生态地貌（`樱花暖春岛`、`金秋麦浪谷`、`碧水湖畔湾`、`森语青苔林`、`初雪奶油镇`）× 3 种城镇规划格局（`十字花街型`、`环城广场型`、`滨水双街型`）× 8 向对称变换与地块/变体随机排布；
  - 每次点击「新游戏」自动抽取全新种子生成不重样的初始小镇，保持 11 栋建筑 100% 门前道路连通，并支持存档/读档精确还原。

### Changed
- **主菜单配乐焕新**（[`bgm_main_menu.wav`](TuanTuanTown/Assets/_Project/Audio/BGM/bgm_main_menu.wav)）：更换为更欢快明朗的 *Happy Adventure* 主题配乐。

### Verified
- `S10AutomatedReview` 双随机种子对比断言（布局差异校验 + 11/11 门前接路 + 存档精确还原）全部 PASS。

---

## [v1.0.3] — 独立游戏级配乐、4 层生态自然环境音与 23 条 Foley 拟音重构（2026-12-10）

### Changed
- **33 轨母带级 WAV 音频资产全面重构**（`Assets/_Project/Audio/` + [`TownAudioBankSO.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/TownAudioBankSO.cs) / [`TownAudioController.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/TownAudioController.cs) / [`S10AudioSetup.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S10AudioSetup.cs)）：
  - **昼夜多轨无缝循环 BGM**（Streaming Stereo Vorbis）：白天 3 曲轮播（*Caketown* / *Cozy Puzzle* / *Town Theme RPG*）、夜晚 2 曲摇篮曲轮播（*Music Box Theme* / *Happy Lullaby*），昼夜切换等功率平滑交叉淡化；
  - **4 层立体生态自然环境音**（CompressedInMemory Stereo）：白昼鸟鸣、夜间虫鸣、柔和雨声、微风与玻璃风铃随昼夜与天气动态混音；
  - **23 条高频 Foley / UI 拟音**（DecompressOnLoad Mono）：引入随机音色变体防听觉疲劳，以及铺路/摆装饰时的 C 大调五声音阶连击递增音高。

### Verified
- `S10_BuildAndVerify` 33 轨音频全量加载与 `AudioMixer` 路由校验 PASS。

---

## [v1.0.2] — 文明 6 式左键平滑运镜、更高默认视角、11 栋初始小镇与卡片式目标面板（2026-12-10）

### Changed
- **相机视角与操控手感升级**：抬升默认地图俯瞰角度，将地图平移改为文明 6 式左键平滑拖动（带惯性阻尼），解决原先视角过低与右键移动生硬不顺手的问题。
- **初始小镇内容扩充**：新局初始小镇由稀疏建筑扩充为 11 栋错落有致的生活/生产建筑、完整步道网络与等距街灯景观。
- **目标与星级面板卡片化重构**：拆分为清晰的已完成 / 待完成状态卡片与可视化进度条，彻底解决原先纯文本堆砌杂乱难读的问题。

### Verified
- `S1 ~ S10` 回归与 `Review_S10_08_Milestones_Panel.png` 视觉验收 PASS。

---

## [v1.0.1] — 治愈风 UI 全面焕新、HarmonyOS 字体、独立 UI Overlay 相机与规则驱动城市规划（2026-12-10）

### Added
- **规则驱动城镇规划器**（[`TownUrbanPlanner.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/TownUrbanPlanner.cs)）：依据城市规划原则自动生成主干道、建筑门前衔接步道、等距路灯、绿化围合与广场小品，彻底消除建筑与道路错位脱节。
- **HarmonyOS Sans SC TMP SDF 字体与独立 URP UI Overlay 相机**（[`CozyUiFontSetup.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/CozyUiFontSetup.cs) / [`CozyUiTheme.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/CozyUiTheme.cs)）：大幅提升全界面中文清晰度与圆润治愈质感，UI 不再受主相机后处理与景深影响。

### Changed
- **欢迎界面与局内 HUD 全面重构**（[`MainMenuController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/MainMenuController.cs) / [`TownS7Hud.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S7/TownS7Hud.cs) / [`CozyHudWidgets.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/CozyHudWidgets.cs)）：重做配色、圆角卡片、层级留白与顶部/底部功能胶囊布局，彻底告别初版拥挤感。

### Verified
- `S1 ~ S10` 自动化验收通过，产出更新后的全套实机对比截图。

---

## [v1.0.0 — S10] — 最终发售里程碑：`M8_UI_Audio_Polish`、AudioMixer 混音、主菜单/换装/图鉴成就/拍照/引导与 Windows 64 位独立 `.exe`（2026-12-10）

### Added
- **治愈系 WAV 音频资产与 `AudioMixer` 5 分组路由（`Assets/_Project/Audio/` + `M8_UI_Audio_Polish`）**：
  - 生成并导入 16 轨无爆音 44.1kHz 治愈 WAV 音频资产（白天五声音阶音乐盒/拇指琴/轻钢琴 BGM、夜晚温柔摇篮曲 BGM、太阳小雨雨声、顽皮大风风声，以及拎起“啾！”/落地“啪叽”/落岗/施工叮当/金币叮咚/爱心波普/UI 轻点/快门/早操号角/烟花升空/烟花绽放/星级晋升礼乐），严格按 `optimize-audio` 规范配置 LoadType（BGM `Streaming` Stereo / 环境音 `CompressedInMemory` / 短 SFX `DecompressOnLoad` Mono + Vorbis）。
  - 创建 [`TownAudioMixer.mixer`](TuanTuanTown/Assets/_Project/Audio/TownAudioMixer.mixer)（5 分组 `Master/BGM/SFX/Ambience/UI` + 5 个暴露参数 + Auto Mixer Suspend）与 [`TownAudioBank_S10.asset`](TuanTuanTown/Assets/_Project/ScriptableObjects/TownAudioBank_S10.asset)。
  - 实现 [`TownAudioController.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/TownAudioController.cs) 与 [`TownAudioSettings.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/TownAudioSettings.cs)：经 `EventBus` 自动驱动昼夜 BGM 交叉淡化、天气环境音、100 团子防爆音节流（单音冷却 + 全局 0.15s 限流 6 声）与暂停 `-6 dB` 闪避，PlayerPrefs 持久化 5 通道音量。
- **完整糖果风发售 UI、玩家个性化与正式发售场景（`M8_UI_Audio_Polish` + `Sandboxes/S10`）**：
  - **主菜单 [`MainMenu.unity`](TuanTuanTown/Assets/_Project/Scenes/MainMenu.unity)** & [`MainMenuController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/MainMenuController.cs)：实时 3D 团团镇微缩舞台（按真轴旋转的 5★ 梦想摩天轮 + 6 只展示团子）、一键「继续游戏」（自动检测 4 槽最新有效存档）、新局、4 槽读档（含损坏主存档一键「恢复备份」）、设置与退出。
  - **正式发售小镇 [`Town_Release.unity`](TuanTuanTown/Assets/_Project/Scenes/Town_Release.unity)** & [`TownReleaseController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/TownReleaseController.cs)：整合 1★→5★ 全量经营 + 世界循环 + 温泉 + 摩天轮奇观烟花庆典 + S10 全套音频与 UI，`DevDebugOverlay` 默认隐藏且锁定仅编辑器/开发版可用。
  - **团子换装与起名面板** [`TuanziCustomizePanel.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S10/TuanziCustomizePanel.cs)：双击跟拍或顶栏打开，支持自定义修改团子名字、自由切换 6 种头顶植物与 6 种糖果淡染色并持久化入 JSON 存档。
  - **小镇图鉴与 12 项治愈成就墙** [`TownProgressionTracker.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/TownProgressionTracker.cs) / [`EncyclopediaAchievementPanel.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/EncyclopediaAchievementPanel.cs) / [`AchievementToastBanner.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/AchievementToastBanner.cs)：覆盖 22 建筑/19 资源/18 职业/6 头顶植物/5 事件/4 科技图鉴与 12 项治愈成就（带解锁横幅提示与 `v4` 存档持久化）。
  - **纯净拍照模式** [`PhotoModeController.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/PhotoModeController.cs)（`H` 键或顶栏按钮隐藏全部 HUD，同步导出 1280×720 无 UI 洁净 PNG 至 `Screenshots/`）、**3 分钟 5 步轻量交互式新手引导** [`TownTutorialController.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/TownTutorialController.cs)（不遮挡核心视野、随时可跳过、完成后记录）及 **暂停与设置面板** [`PauseSettingsModal.cs`](TuanTuanTown/Assets/_Project/Scripts/M8_UI_Audio_Polish/PauseSettingsModal.cs)（`Esc` 统一优先级链）。
  - 升级 JSON 存档至 **`v4`**（含 `polishStateJson` SHA-256 校验与 `v1/v2/v3` 全版本向后兼容），新增 [`S10AudioSetup.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S10AudioSetup.cs)、[`S10ReleaseSetup.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S10ReleaseSetup.cs)、[`S10BuildPipeline.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S10BuildPipeline.cs) 与 [`S10AutomatedReview.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S10AutomatedReview.cs)。

### Fixed (Post `pi-agent` Read-Only Code Audit)
- **P0-1 & P0-2 读档前全量预校验**：为 `GridBuildingController` 实现 `ISaveableValidator`（含 `RemapLegacyZoneSave` 跨代坐标映射校验与 `TryPlaceDecor` 失败抛异常）、为 `TownWorkforceCoordinator` 实现 `ITownPopulationSaveValidator`（对照 `gridStateJson` 预校验全体团子岗位建筑引用与合法坐标），在任何活场景被改动前拦截坏存档。
- **P0-3 `.bak` 有效备份防污染**：加固 `TownSaveStorage.TryWriteSlot`，写入覆盖损坏主 `.json` 时不再用损坏主文件覆写最后一份有效 `.bak`。
- **P0-4 Standalone URP/Unlit 多变体锚定与发版目录清理**：在 `TownAudioBank_S10.runtimeShaderAnchors` 锚定 Opaque / Alpha / Additive 三份 `URP/Unlit` 材质确保雨丝/彩虹/烟花在独立 `.exe` 零粉屏，并通过 `S10UrpLitShaderStripper` 裁剪无用 `URP/Lit` 变体，打包完成后自动清理 `_BurstDebugInformation_DoNotShip` 目录。
- **P1/P2 交互与细节打磨**：统一 `TownReleaseController` 为 `Esc` 单一调度者、在暂停/拍照/改名/过场淡出时严格隔离建筑/抓扔/镜头输入、`TownCameraController` 滚轮与拖拽增加 `PointerOverUIChecker` 拦截、主菜单损坏槽增加一键「恢复备份」与真轴摩天轮旋转、读档期间抑制 `TownProgressionTracker` / `AchievementToastBanner` 虚假成就弹窗、延迟音量滑块 `PlayerPrefs.Save()` 落盘并补齐全局 SFX 限流。

### Verified
- **S10 自动化验收（12/12 PASS，0 Error）**：[`S10_Verification_Report.md`](ReviewCaptures/S10/S10_Verification_Report.md) — 产出 7 张 1280×720 URP 实机截图，100 团子 + 全套 AudioMixer + 完整 Release UI 实机渲染 **`357.7 FPS`**（≥ 60 FPS），532 Prefab 共享 3 材质 `UnsharedMatCount = 0`，`EditorBuildSettings` 前 12 项 S1~S9 顺序完整保留。
- **S1 ~ S10 全量只读回归（110/110 PASS，0 Error）**：`S1` 17/17、`S2` 7/7、`S4` 12/12、`S5` 12/12、`S6` 12/12、`S7` 14/14、`S8` 12/12、`S9` 12/12、`S10` 12/12。
- **Windows 64 位独立 `.exe` 打包与实机冒烟（PASS）**：[`S10BuildPipeline.BuildWindowsRelease`](TuanTuanTown/Assets/_Project/Scripts/Editor/S10BuildPipeline.cs) 成功构建 `Builds/TuanTuanTown_Win64/TuanTuanTown.exe`（224 MB，0 Errors），实机窗口运行 14s 存活无崩溃、优雅退出，完整日志 `0 Exception / 0 Shader error / 0 Error` 且 `[MainMenu] Ready · Cozy 3D Stage & AudioMixer initialized.` 正常就绪。

---

## [S9] — S9 4★~5★ 高级建筑 `Art_Pack3`、终局摩天轮奇观、烟花庆典与无尽沙盒

### Added
- **`Art_Pack3` 3D 资产（87 Prefab，严格复用 3 共享 GPU-Instanced 材质）**：
  - 新增 5 座 4★~5★ 核心建筑：`B_GardenVilla`（花园别墅 `4×4`）、`B_FineCraftFactory`（精致工艺厂 `4×4`）、`B_OnsenBathhouse`（露天温泉汤屋 `5×4`，含 4 个泡汤点位）、`B_ClawArcade`（抓娃娃游乐厅 `4×4`）及 5★ 终局奇观 `B_DreamFerrisWheel`（团团梦想摩天轮 & 庆典钟楼，3 阶段建造模型 + `WheelRotor` 独立旋转轮盘与 12 只保持竖直的彩色座舱）。
  - 补齐 6 种头顶植物（嫩芽/四叶草/雏菊/蘑菇/草莓/向日葵）与 4★~5★/隐藏装扮（护目镜、温泉毛巾+柚子、庆典王冠，合计 18 职业装扮）。
- **4★~5★ 经济、片区 4、露天温泉、终局奇观、烟花庆典与无尽沙盒**：
  - 扩展 `TownResourceTypes` / `EconomyConfig_S9`（彩绘玻璃、精致构件、庆典烟花包、招牌奶油蛋糕、豪华大福便当）与 4★~5★ 片区 4（`136×112m`）增量 NavMesh 解锁。
  - 新增 [`WonderAndCelebrationController.cs`](TuanTuanTown/Assets/_Project/Scripts/M7_WorldLoop/WonderAndCelebrationController.cs) 与 [`WonderFireworksVfx.cs`](TuanTuanTown/Assets/_Project/Scripts/M7_WorldLoop/WonderFireworksVfx.cs)：3 阶段奇观建造、平滑旋转摩天轮、全镇烟花庆典过场（夜景切换 + 多彩烟花 + 镜头环绕 + 全镇欢呼 `(^▽^)` + 5★ 毕业贺卡）及无缝切换无尽沙盒模式。
  - 升级 JSON 存档至 `v3`（含 `wonderStateJson` SHA-256 校验、`ISaveableValidator` 读档前预校验与读档失败全内存原子回滚，并支持真实 `Town_S8` `56×44` → `Town_S9` `68×56` 跨代无缝坐标迁移）。
  - 新增 [`Test_S9_WonderAndPack3.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S9_WonderAndPack3.unity)、[`Town_S9.unity`](TuanTuanTown/Assets/_Project/Scenes/Town_S9.unity)、[`S9AssetImporter.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S9AssetImporter.cs)、[`S9SandboxSetup.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S9SandboxSetup.cs) 与 [`S9AutomatedReview.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S9AutomatedReview.cs)。

### Verified
- **只读代码审计与 P0/P1 加固**：通过 `pi-agent`（`codex/gpt-6.2-sol` high）只读审计并修复全部 P0/P1 问题（真实 S7/S8 `56×44`→S9 `68×56` 跨代坐标与地表迁移、读档前预校验保护进行中庆典、商队补位循环上界与特殊订单隔离、奇观单实例与按实际阶段造价退款、庆典天气/镜头/VFX 幂等还原、无尽沙盒前置毕业校验）。
- **S9 自动化验收（12/12 PASS，0 Error）**：[`S9_Verification_Report.md`](ReviewCaptures/S9/S9_Verification_Report.md) — Pack1(228)+Pack2(217)+Pack3(87)=532 Prefab 严格共享 3 材质（`UnsharedMatCount = 0`），产出 7 张 1280×720 URP 实机截图，100 团子 + Pack3 + 旋转摩天轮 + 温泉蒸汽压力渲染 `298.8 FPS`。
- **S1 ~ S9 全量只读回归（98/98 PASS，0 Error）**：`S1` 17/17、`S2` 7/7、`S4` 12/12、`S5` 12/12、`S6` 12/12、`S7` 14/14、`S8` 12/12、`S9` 12/12。

---

## [S8] — S8 轻昼夜、治愈天气、搞笑随机事件与研究院科技树

### Added
- **`M0_Core` 世界循环契约与向后兼容 v2 JSON 存档**：
  - 新增 [`WorldLoopContracts.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/WorldLoopContracts.cs)（`WorldWeatherType`、`WorldEventType`、`TownTechId`、`IWorldLoopModifiers`、`TownWorldLoopRegistry` 及 S8 生命周期事件）。
  - 扩展 `SaveContracts.cs` / `SaveLoadManager.cs` / `TownSaveStorage.cs` 至 `v2`（`worldLoopStateJson` 纳入 SHA-256 防篡改校验，保持 `v1` S7 旧存档零报错向后兼容加载）。
- **`M7_WorldLoop` 全量实现**（仅引用 `Core` / `TuanziVisual` / `TuanziAI` / `EconomyProd`，零越界零循环依赖）：
  - [`DayNightCycleController.cs`](TuanTuanTown/Assets/_Project/Scripts/M7_WorldLoop/DayNightCycleController.cs)：平滑昼夜光照/环境光/雾效与全局 Shader 参数（`_TTT_WorldLoopActive` / `_TTT_NightGlowFactor` / `_TTT_DayNightTint`），夜晚自动点亮窗户自发光与路灯暖光、白天柔和熄灭；支持 `1×/2×/3×/5×` 倍速联动与「跳过黑夜」。
  - [`WeatherController.cs`](TuanTuanTown/Assets/_Project/Scripts/M7_WorldLoop/WeatherController.cs)：晴天基准、太阳小雨（农田/果园 `+50%` 产出、户外团子头顶荷叶雨伞且雨停收回）、顽皮大风（工坊 `+35%` 提效、阵风吹动团子安全围绕质心打滚且严格约束在可走 NavMesh 与解锁边界内、风车旋转与草叶摇曳增强）。
  - [`RandomEventController.cs`](TuanTuanTown/Assets/_Project/Scripts/M7_WorldLoop/RandomEventController.cs)：5 个零拆家惩罚搞笑事件——午后集体犯困潮（半数干活团子 `Slack_Sleep`，可拎起摇醒或早操广播唤醒）、迷路商队（限时 2× 金币特惠单）、团子大胃王日（饱食消耗 `2×` 且吃饱工作 `2×`）、彩虹丰收节（天空双彩虹 + 心情锁满 100% + 农田/工坊双倍产出）、神秘隐藏团子来访（抓进镇长广场或喂食免费收编）。
  - [`TechTreeController.cs`](TuanTuanTown/Assets/_Project/Scripts/M7_WorldLoop/TechTreeController.cs)：团子研究院 4 项消耗金币+快乐爱心的实用科技——铺路提速（道路移速额外 `+30%`）、搬运小推车（单次产出/运量 `×2`）、早操唤醒广播喇叭（一键唤醒全镇摸鱼/罢工团子）、智能自动排班表（每 3s 自动为空岗补派空闲团子）。
  - [`WorldLoopManager.cs`](TuanTuanTown/Assets/_Project/Scripts/M7_WorldLoop/WorldLoopManager.cs) & [`WorldLoopConfig_S8.asset`](TuanTuanTown/Assets/_Project/ScriptableObjects/WorldLoopConfig_S8.asset)：统一编排并实现 `IWorldLoopModifiers` 与 `ISaveable`。
- **场景、HUD 与自动化验收**：
  - 新增 [`Test_S8_WorldLoop.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S8_WorldLoop.unity)（含手动/自动触发昼夜、3 天气、5 事件、4 科技的 `Test_S8` 测试台）与 [`Town_S8.unity`](TuanTuanTown/Assets/_Project/Scenes/Town_S8.unity)（整合 S7 经营 + S8 世界循环，清爽玩家 Cozy HUD + 默认隐藏 `DevDebugOverlay`，`EditorBuildSettings` 既有前 8 项顺序完整保留）。
  - 新增 [`S8SandboxSetup.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S8SandboxSetup.cs) 与 [`S8AutomatedReview.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S8AutomatedReview.cs)。

### Verified
- **只读代码审计与 P0/P1/P2 加固**：完成 `pi-agent`（`codex/gpt-6.2-sol`）全量只读审计并修复全部发现项，涵盖读档中途失败全内存快照回滚、`IsTemporaryVisitor` 访客人口严格隔离、v1→v2 存档严格版本边界与枚举校验、迷路商队重复读档幂等与卡位保留、大风打滚子步防穿墙、犯困潮靶向追踪与提前结束唤醒、神秘访客抓扔飞行期延迟收编，以及场景切换/卸载光照视觉还原。
- **S8 自动化验收（12/12 PASS，0 Error）**：[`S8_Verification_Report.md`](ReviewCaptures/S8/S8_Verification_Report.md) — 产出 6 张 1280×720 URP 实机截图（夜景路灯、太阳小雨顶荷叶、大风打滚、双彩虹事件、研究院科技树、100 团子含完整 AI 与世界循环压力 `226.3 FPS`），445 Prefab 严格共享 3 材质（`UnsharedMatCount = 0`）。
- **S1 ~ S8 全量只读回归（86/86 PASS，0 Error）**：`S1` 17/17、`S2` 7/7、`S4` 12/12、`S5` 12/12、`S6` 12/12、`S7` 14/14、`S8` 12/12（`226.3 FPS`）。

---

## [S7] — S7 完整经营与收尾

### Added
- **Pack2 接入 Unity 与 445 Prefab 三材质基线**：`Art_Pack2` 217 个 FBX 接入后，Pack1 + Pack2 合计 445 个 Prefab 统一共享 `Palette` / `WindowGlow` / `FairyGlow` 3 材质。
- **`Town_S7` 收尾验证与 4 槽原子 JSON 存档**：落地 `Town_S7`、4 存档槽及原子 JSON 备份/恢复流程。

### Verified
- 正式 `Town_S7` 在运行时增量更新片区导航。跨进程存档和两组各 3 游戏小时的经济模拟通过。 [S7 收尾报告](ReviewCaptures/S7Closeout/S7_Closeout_Report.md)

---

## [v0.6.2-art-pack2] — S6 剩余美术线 `Art_Pack2`（2★~3★ 中级 3D 资产包，2026-12-09）

> **Git 状态**：由 `art/s6-pack2-midtier-assets`（Pilot `5d3a278` → Batch 1 `221af78` → Batch 2 `e701831` → Batch 3 `d2caeaf` → 全量 12 建筑去同质化建筑造型重构 `24157df`）合并至 `main`（`3a379ae`）并打标签 `v0.6.2-art-pack2`。

### Added
- **217 个 Unity-ready Pack2 FBX 资产**（[`UnityExport/Pack2/`](UnityExport/Pack2/) & [`ArtSource/Pack2/`](ArtSource/Pack2/)，复用 64 色糖果色板 `T_Pack1_Palette.png` 与严格 3 个共享材质 `M_Pack1_Palette` / `M_Pack1_WindowGlow` / `M_Pack1_FairyGlow`）：
  - **192 座 2★~3★ 中级建筑**（12 座核心建筑 × `Lv1~Lv4` 升级形态 × `A/B/C/D` 4 种变体，全面去同质化，去除屋顶大道具拐杖，每座均具独立建筑体量、地台铺装、屋顶构造与夜晚暖光表现）：
    - `B_TuanziWarehouse`（`3×3`，拱顶重木货运库 + 抬高装卸货月台与悬臂吊车）
    - `B_ResearchInstitute`（`4×3`，圆柱开缝穹顶天文台 + 黄铜望远镜 + 弧形玻璃实验室）
    - `B_StoneQuarry`（`3×3`，露天三阶采石岩壁 + 发光水晶脉 + 粗木矿洞 + 铁轨矿车与选矿塔）
    - `B_StrawberryOrchard`（`4×4`，70% 面积白肋拱形玻璃草莓温室 + 阶梯红草莓田 + 分拣木屋）
    - `B_DairyRanch`（`4×4`，四段折坡 Gambrel 红白大谷仓 + 超高圆柱筒仓 + 挤奶棚与牧场围栏）
    - `B_MaterialWorkshop`（`4×3`，三联锯齿发光天窗厂房 + 开放锯木棚 + 圆拱发光红砖窑）
    - `B_MilkTeaShop`（`4×3`，圆筒全弧面玻璃奶茶吧台亭 + 高脚凳 + 波浪滴落奶油糖霜檐）
    - `B_CraftWorkshop`（`4×3`，45° 斜坡玻璃采光画室顶 + 弧形玻璃陶艺展塔 + 彩色染布晾晒架与画架）
    - `B_ConvenienceStore`（`3×3`，正面 75% 全敞开集市大货棚 + 大单坡悬挑彩条顶 + 阶梯蔬果架与彩旗）
    - `B_CornerCafe`（`3×3`，巴黎 45° 斜切转角大门 + L 型落地格栅窗 + 玻璃阳光房 + 八角时钟角楼）
    - `B_CreamApartment`（`4×3`，高密度 2~3.5 层居民公寓 + 外置折返楼梯 + 差异化生活阳台晾衣/花箱/遮阳篷）
    - `B_WarmCanteen`（`4×4`，宽体重木构大食堂 + 屋脊排烟气楼 Monitor Roof + 明档红砖蒸笼灶台与暖帘餐廊）
  - **12 款 2★~3★ 新职业配饰**（精准贴合 `1.0m` 团子 `Socket_Head / Hand_R / Back`）：学者（博士帽+烧瓶+背负蓝图）、牛仔（牛仔帽+牛奶桶）、手艺人（贝雷帽+调色板）、甜点师（甜点师帽+珍珠奶茶）、店员（遮阳帽+托盘+算盘）*(采石小站直接复用 Pack1 矿工装)*。
  - **13 款互补主题街景小品与灯具**：10 款小品（咖啡伞桌、甜点牌、水车、牧场栅栏、矿轨、矿车、奶茶立牌、集市摊、火锅餐桌、公寓公告亭）+ 3 款暖光商业/食堂灯饰。
- **全套渲染自检与合规审计**：[`ArtSource/Pack2/Previews/`](ArtSource/Pack2/Previews/)（含全套 12 建筑昼夜全景合照 `Preview_Pack2_GrandTown_Day/Night/DayNight.png`、单建筑 16 宫格、四视图与配饰穿戴图）及自动化审计报告 [`Pack2_Audit_Report.json`](ArtSource/Pack2/Pack2_Audit_Report.json)。

### Verified
- **Pack2 全量自动化合规审计（217/217 PASS）**：`UnsharedMatCount = 0`，全部 192 座建筑严格居中落格（`3×3 ≤ 5.96m`、`4×3 ≤ 7.96×5.96m`、`4×4 ≤ 7.96m`）且脚底归零；`ArtSource/Pack1/`、`UnityExport/Pack1/`、`TuanTuanTown/` 零意外修改。

---

## [v0.6.1-review-fixes] — 审阅 P0/P1 缺陷修复与回归验证（2026-12-08）

> **Git 状态**：合并自 `fix/s6-review-p0-p1`，修复外部代码审阅确认的 **3 个 P0 阻塞与 3 个 P1 运行期缺陷**（详见 [`REVIEW_AND_AUDIT_GUIDE.md`](REVIEW_AND_AUDIT_GUIDE.md) 第 6.4 节）。

### Fixed
- **工程干净导入（P0-1）**：移除 [`manifest.json`](TuanTuanTown/Packages/manifest.json) 与 [`packages-lock.json`](TuanTuanTown/Packages/packages-lock.json) 中未引用的本地 `cn.tuanjie.ai.generators`（`.codely-cli` 路径）依赖，保证干净检出可直接冷启动导入。
- **HUD 点击与镜头双击拦截（P0-2 / P1-4 / P1-7）**：为 [`TownMvpHud.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs) 的 `MVP_HUD_Canvas` 补齐 `GraphicRaycaster` 以接通 uGUI 按钮点击；[`TownCameraController.cs`](TuanTuanTown/Assets/_Project/Scripts/M1_Camera/TownCameraController.cs) 接入 `PointerOverUIChecker` 拦截 UI 上的双击跟拍；[`GodHandGrabber.cs`](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GodHandGrabber.cs) 在禁用、停用或窗口失焦时通过 `CancelGrab()` 安全松手。
- **构建场景列表保护与批处理一致性（P0-3 / P2-1 / P2-2）**：[`S1SandboxSetup.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S1SandboxSetup.cs) 与 [`S2SandboxSetup.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S2SandboxSetup.cs) 改为 `RegisterBuildScene` 增量追加并保留现有顺序/启用状态；[`S2AutomatedReview.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S2AutomatedReview.cs) 补齐 `VerifyOnlyFromBatchMode`；[`S4AssetImporter.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S4AssetImporter.cs) 同步清理过时 `"204"` 菜单文案。
- **快存读档与施工进度恢复（P1-1 / P1-2）**：完善 [`TownMvpController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs)、[`GridBuildingController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs) 与 [`PlacedBuildingInstance.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacedBuildingInstance.cs)——读档会移除存档后招募的团子、重建被销毁团子、按原 `instanceId` 恢复岗位并还原库存/生产与施工进度；`TrySetVariant` 在施工中换款保留剩余工期；拆除网格对象时先 `SetActive(false)` 避免同帧 NavMesh 重建残留旧几何。
- **原子批量扣费与可走招募校验（P1-3 / P1-8）**：[`ResourceInventory.cs`](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/ResourceInventory.cs) 先按资源类型汇总（含同资源重复条目）再整笔校验/扣减，全部扣减完成后发布 `ResourceChangedEvent`；[`BuildingProductionState.cs`](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/BuildingProductionState.cs) 与 [`TownEconomyManager.cs`](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs) 完善扣费失败与存档解析保护；招募团子先校验可到达 NavMesh 落点再扣费。

### Verified
- **无 `.codely-cli` 隔离工作树冷启动 + 60 项全量回归（PASS）**：
  - 首次导入退出码 `0`（`v0.3=204`, `current=228` FBX，保护目录零意外改动）。
  - `S1` **17/17 PASS**（100 团子 `638.4 FPS`）、`S2` **7/7 PASS**、`S4` **12/12 PASS**、`S5` **12/12 PASS**（100 团子 AI `529.8 FPS`）、`S6` **12/12 PASS**（100 团子 MVP `350.6 FPS`，含 `HudRaycaster=True` 与 `DuplicateCostBlocked=True`）。

---

## [v0.6-s6-economy-mvp] — S6 `M6_EconomyProd` & `Town_MVP`（2026-12-08）

> **Git 状态**：由 `feat/m6-economy-mvp`（`462c836` + 文档提交）通过 Review Gate 合并至 `main` 并打标签 `v0.6-s6-economy-mvp`，同步推送至 GitHub `origin/main`。

### Added
- **`M0_Core` 经济与劳动力契约扩展**：
  - [`TownResourceTypes.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/TownResourceTypes.cs)：定义 `TownResourceType`（`Wood` / `Wheat` / `Bread` / `Gold`）与 `ResourceAmount`。
  - [`IEconomyService.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/IEconomyService.cs) & [`IWorkforceService.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/IWorkforceService.cs)：提供服务定位器 `TownEconomyServiceRegistry` / `TownWorkforceServiceRegistry` 与 `ITownWorkerInfo` 契约。
  - [`CoreEconomyEvents.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/CoreEconomyEvents.cs)：新增 `BuildingSelectedEvent`、`ResourceChangedEvent`、`ProductionCompletedEvent`、`PopulationChangedEvent`、`EconomyActionFeedbackEvent`、`TuanziConsumedFoodEvent`、`WorkforceAssignmentChangedEvent`、`MilestoneGoalUpdatedEvent`。
- **`M6_EconomyProd` 模块实现**（仅依赖 `TuanTuanTown.Core`）：
  - [`EconomyConfigSO.cs`](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/EconomyConfigSO.cs) & [`EconomyConfig_S6.asset`](TuanTuanTown/Assets/_Project/ScriptableObjects/EconomyConfig_S6.asset)：数据驱动配置 1★ 初始资源/仓库上限、配方周期、建造与升级成本、50% 拆除返还、招募成本与 1★ 阶段目标。
  - [`ResourceInventory.cs`](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/ResourceInventory.cs)：实现仓库上限夹紧、原子批量扣费与产销累计统计。
  - [`BuildingProductionState.cs`](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/BuildingProductionState.cs) & [`TownEconomyManager.cs`](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs)：叠加团子三围效率（元气 `1.2×` / 饥饿 `0.5×`）与建筑等级倍率；驱动伐木营地（原木）、麦田农场（小麦）、面包房（小麦→软绵面包）、蘑菇小木屋（`+3` 人口/座及升级扩容）、镇长广场（金币产出、招募、1★ 目标与全镇鼓舞），实现 `ISaveable` JSON 序列化/反序列化。
- **隔离沙盒与首个完整可玩 MVP 场景**：
  - [`Test_S6_EconomyProd.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S6_EconomyProd.unity)（[`S6EconomySandboxController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/S6EconomySandboxController.cs)、[`S6MockTownBuilding.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/S6MockTownBuilding.cs)）：不依赖 M4/M5 独立验证数值、效率倍率、缺麦暂停恢复、成本拦截与 `ISaveable`。
  - [`Town_MVP.unity`](TuanTuanTown/Assets/_Project/Scenes/Town_MVP.unity)（[`TownMvpController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs)、[`TownMvpHud.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs)）：串联 M1~M6，提供顶栏资源/人口/1★ 目标 HUD、倍速与免费建造开关、底部建造/铺路/拆除栏、建筑面板一键 `+`/`-` 排班、招募、全镇鼓舞与产出飘字。
- **项目文档与会话整理**：新增 [`README.md`](README.md)、[`HANDOFF.md`](HANDOFF.md)、[`CHANGELOG.md`](CHANGELOG.md)、[`REVIEW_AND_AUDIT_GUIDE.md`](REVIEW_AND_AUDIT_GUIDE.md)，并统一规范全部 7 个项目 Session 标题与标签。

### Changed
- [`GridBuildingController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs) & [`GridDefinitions.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridDefinitions.cs)：新增默认关闭的 `EnforceEconomyCosts` 开关（保证 S4/S5 零回归），接入建造/升级成本拦截、红/绿预览联动、拆除 50% 返还与建筑选中广播。
- [`TuanziAIController.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs) & [`TownWorkforceCoordinator.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TownWorkforceCoordinator.cs)：实现 `ITownWorkerInfo` 与 `IWorkforceService`，接通真实面包库存消耗与零库存干粮降级兜底、小木屋等级回体力加成以及面板与 `BuildingDropZone` 双轨同步。

### Verified
- **S6 自动化验收（12/12 PASS）**：[`S6_Verification_Report.md`](ReviewCaptures/S6/S6_Verification_Report.md) — 100 团子 + 经济 + MVP HUD 实机 URP 渲染 `303.4 FPS`，6 张 1280×720 实机截图校验有效。
- **全量只读回归（PASS）**：`S1` 17/17（`511.4 FPS`）、`S2` 7/7、`S4` 12/12、`S5` 12/12（`520.5 FPS`）。

---

## [v0.5-s5-tuanzi-ai] — S5 `M5_TuanziAI` 自主 AI 与摸鱼系统（2026-12-08）

> **Git 提交**：`139ba10`（合并 `feat/m5-tuanzi-ai` @ `c9237b5`）

### Added
- **`M5_TuanziAI` 自主行为与三围系统**（仅引用 `Core` + `TuanziVisual`）：
  - [`TuanziAIController.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs) & [`TuanziNeedsConfigSO.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziNeedsConfigSO.cs)：9 态自主状态机与饱食/体力/心情三围数值、GDD 效率倍率（元气 `1.2×`、饥饿 `0.5×`）、`Slack_Sleep` 摸鱼流口水、`15s` 鼓腮小罢工与屋顶抛落安全弹射。
  - [`TuanziWardrobe.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziWardrobe.cs) & [`TuanziProfessionCatalogSO.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziProfessionCatalogSO.cs)：支持 10 大职业与 23 款挂点配饰动态换装及头顶植物切换（最大角度误差 `2.50°`）。
  - [`TuanziMoodBubble3D.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs)：零碰撞体、带 `SortingGroup` 与帽顶净空避让的 3D 中文情绪/吐槽气泡（配套 Shader：`TuanTuanTown/SpeechBubble`、`MoodIcon`、`DynamicText`）。
  - [`TownWorkforceCoordinator.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TownWorkforceCoordinator.cs) & [`BuildingDropZone.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/BuildingDropZone.cs)：打通 M3 抓扔中断/落圈上岗与 M4 建筑生命周期（在建/完工/搬迁/拆除）解耦桥接，支持道路 Area 3 优先寻路（路速 `3.55m/s` vs 草地 `2.63m/s`）与多工位间距站位。
- **测试沙盒**：[`Test_S5_TuanziAI.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S5_TuanziAI.unity)（[`S5SandboxController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S5/S5SandboxController.cs)）。

### Verified
- **S5 自动化验收（12/12 PASS）**：[`S5_Verification_Report.md`](ReviewCaptures/S5/S5_Verification_Report.md) — 100 只穿戴职业装 AI 团子 URP 渲染 `440.9 FPS`，附 6 张 1280×720 实机截图。

---

## [v0.4-s4-grid-building] — S4 `M4_GridBuilding` 网格自由建造与 Pack1 v2.1（2026-12-08）

> **Git 提交**：`ac374e4`（合并 `feat/m4-grid-building`：`954b70f`、`5b5772d`、`b74e737`）

### Added
- **`M4_GridBuilding` 核心系统**（仅引用 `Core` + `Unity.AI.Navigation`）：
  - [`TownGridData.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/TownGridData.cs)、[`GridBuildingController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs)、[`PlacementPreviewController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacementPreviewController.cs)：实现 `2.0m` 主格与 `1.0m` 子格双精度网格、红/绿合法性高亮预览、R 键 90° 旋转、越界/重叠拦截、拱门跨路叠加、Lv1~Lv4 原地升级与 A/B/C/D 变体切换、施工围栏与建成 Q 弹动效、免费搬迁与拆除。
  - [`RoadAutoTiler.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/RoadAutoTiler.cs)：10 种风格道路 4 邻接 16 掩码自动拼接（含多路口与擦除自动刷新）。
  - [`TownGroundPaintController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/TownGroundPaintController.cs)：新增 12 种非道路地面程序化材质（`TuanTuanTown/MeadowGridS4`），支持 1×1 / 3×3 / 全图刷涂、网格线开关与 `ISaveable` 地表存档还原。
  - [`TownNavMeshManager.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/TownNavMeshManager.cs)：建筑放置/搬迁/拆除后增量烘焙 NavMesh（平均约 `4.5ms`）。
- **Pack1 v2.1 资产导入与扩充**：[`S4AssetImporter.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S4AssetImporter.cs) 导入并构建 **228/228** 共享 3 材质（`Palette`、`WindowGlow`、`FairyGlow`，`UnsharedMatCount = 0`）Prefab；在 Pack1 v2.0 基础上新增 **20 种城镇动物**（6 鸟类 + 6 宠物 + 8 农场/野生动物）与 **4 款栖息小品**，并实现生态小动物运动。
- **自定义 Shaders**：新增 `TuanTuanTown/SoftToonGlow`、`TuanTuanTown/GridPreviewOverlay`、`TuanTuanTown/MeadowGridS4`。
- **测试沙盒**：[`Test_S4_GridBuilding.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S4_GridBuilding.unity)（[`S4SandboxController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S4/S4SandboxController.cs)）。

### Verified
- **S4 自动化验收（12/12 PASS）**：[`S4_Verification_Report.md`](ReviewCaptures/S4/S4_Verification_Report.md)，附 7 张 1280×720 实机截图。

---

## [v0.3-s3-pack1-v2] — S3 `Art_Pack1 v2.0` 3D 资产包重构与扩量（2026-12-07）

> **Git 提交**：`99ccdc5`（合并 `art/s3-pack1-core-assets`：`1f718cc` v1.1 → `cd08779` v2.0）

### Added
- **204 个 Unity-ready FBX 资产**（[`UnityExport/Pack1/`](UnityExport/Pack1/) & [`ArtSource/Pack1/`](ArtSource/Pack1/)）：
  - **80 座建筑**：5 座核心建筑（`TownPlaza`、`MushroomCottage`、`LumberCamp`、`WheatFarm`、`CozyBakery`）× `Lv1~Lv4` 升级形态 × `A/B/C/D` 4 种变体。
  - **51 个道路与草块**：10 种风格道路 × 5 类拓扑件（直/弯/T/十字/端头）+ 1 个草地块（匹配 `2.0m` 道路宽与 `1.66m` 有效路面）。
  - **50 个环境造景**：10 类地面块、10 类绿化、10 类花卉、10 类昼夜发光路灯、10 类街道小品（后在 S4 v2.1 扩充为 54 个）。
  - **23 款团子配饰**：10 大职业帽/道具与多款头顶替换植物，精准贴合 `1.0m` 团子 `Socket_Head / Sprout / Hand_R / Back`。
- **共享 64 色糖果色板**（1024×1024）与 Blender 四视图 / 16 宫格 / 昼夜街景自检预览图（[`ArtSource/Pack1/Previews/`](ArtSource/Pack1/Previews/)）。

### Changed
- 按 4 倍以上比例重构尺度标准并更新 [`Docs/GDD_TuanTuanTown.md`](Docs/GDD_TuanTuanTown.md) 至 v2.0 网格规范（主格 `2.0m × 2.0m`、子格 `1.0m × 1.0m`）。

---

## [v0.2-s2-grab-physics] — S2 `M3_GrabPhysics` “无情大手”物理抓扔（2026-12-07）

> **Git 提交**：`bde53e2`（合并 `feat/s2-grab-physics` @ `b4ff273`）

### Added
- **`M3_GrabPhysics` 核心交互系统**（仅引用 `Core` + `TuanziVisual`）：
  - [`GodHandGrabber.cs`](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GodHandGrabber.cs)、[`TuanziGrabbable.cs`](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/TuanziGrabbable.cs)、[`GrabDropZoneTrigger.cs`](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GrabDropZoneTrigger.cs)、[`GrabPhysicsConfig.cs`](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GrabPhysicsConfig.cs)：实现射线拎起、弹簧阻尼悬空、无视差抛物线甩飞、墙壁反弹零穿地、落点光圈提示与目标区吸附回调（`TuanTuanTown/DropRing` Shader）。
- **测试沙盒**：[`Test_S2_GrabPhysics.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S2_GrabPhysics.unity)（[`S2SandboxController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S2/S2SandboxController.cs)）。

### Changed
- **主角团子 `v1.4` 升级**：优化干净腋下挂点与动画 `CrossFade` 平滑过渡，拎起联动 `(⊙口⊙)` + `Grabbed_Struggle` + `Stretch` 拉伸，落地触发 `Squash` + `(@_@)` 晕眩 + `GetUp` 起身。

### Verified
- **S2 自动化验收（7/7 PASS）**：[`S2_Verification_Report.md`](ReviewCaptures/S2/S2_Verification_Report.md)，附 4 张 1280×720 实机截图。

---

## [v0.1-s1-camera-visual] — S1 工程骨架、`M0/M1/M2` 与 URP 基建（2026-12-07）

> **Git 提交**：`832582f`（合并 `feat/s1-core-camera-visual`：`19e3b6d`、`4f3494c`、`2d9c978`）

### Added
- **团结引擎 URP 工程骨架**：在 [`TuanTuanTown/`](TuanTuanTown/) 初始化 `2022.3.61t15`（Tuanjie `1.6.14`）URP `14.1.0` 工程及 `M0 ~ M8` 共 **9 个独立 `.asmdef` 模块骨架**。
- **`M0_Core` 底座**：[`EventBus.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/EventBus.cs)、[`CoreEvents.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/CoreEvents.cs)、[`ISaveable.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/ISaveable.cs)、[`ICameraFollowTarget.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/ICameraFollowTarget.cs)、[`IGrabDropZone.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/IGrabDropZone.cs)、[`ITownBuilding.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/ITownBuilding.cs)。
- **`M1_Camera` 镜头系统**：[`TownCameraController.cs`](TuanTuanTown/Assets/_Project/Scripts/M1_Camera/TownCameraController.cs) & [`TownCameraConfig.cs`](TuanTuanTown/Assets/_Project/Scripts/M1_Camera/TownCameraConfig.cs) — 中长焦 `FOV 35°`、默认 `35°` 俯角、缩放联动俯角（`30°~48°`）、中键拖拽旋转与俯仰（`18°~65°` 钳位）、边界限位与双击跟拍。
- **`M2_TuanziVisual` 团子表现与自定义 Shaders**：导入 `PF_Tuanzi_Base.prefab`，实现 `TuanTuanTown/SoftToonLit`、`FaceDecal`、`StylizedGround` Shader，绑定 6 个模块化挂点、3 个同步 BlendShape、8 种 FaceAtlas 表情与 6 个核心动画剪辑。
- **测试沙盒**：[`Test_S1_VisualAndCamera.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S1_VisualAndCamera.unity)（[`S1SandboxController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S1/S1SandboxController.cs)）。

### Verified
- **S1 自动化验收（17/17 PASS）**：[`S1_Verification_Report.md`](ReviewCaptures/S1/S1_Verification_Report.md) — 100 团子同屏 1280×720 MSAA 4x 实机 URP 帧率 `696.3 FPS`（`1.44 ms/frame`），附 4 张实机截图。

---

## [0.0.1-s0] — S0 项目立项、团子素体 `v1.3` 与策划案（2026-12-07）

> **Git 提交**：`682042c`、`f8f5d7d`

### Added
- **主角长草颜团子 3D 资产（`v1.0 → v1.3`）**：完成 Blender 程序化建模与迭代记录（[`ArtSource/Characters/Tuanzi/`](ArtSource/Characters/Tuanzi/)），导出 `Tuanzi_Base.fbx`、身体/嫩芽贴图、8 格 `T_Tuanzi_FaceAtlas.png` 与 [`TuanziExpressionController.cs`](UnityExport/Characters/Tuanzi/Scripts/TuanziExpressionController.cs) 至 [`UnityExport/Characters/Tuanzi/`](UnityExport/Characters/Tuanzi/)。
- **核心策划与路线图文档**：定稿 [`Docs/GDD_TuanTuanTown.md`](Docs/GDD_TuanTuanTown.md)（GDD v1.0）与 [`Docs/Development_Roadmap_And_Review_Plan.md`](Docs/Development_Roadmap_And_Review_Plan.md)（S0 ~ S10 模块化进度与 Review Gate 规范），建立 Git 仓库并推送至 `Asuka-WILLE/Gift_for_Bei`。
