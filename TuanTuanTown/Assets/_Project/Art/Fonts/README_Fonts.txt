《团团镇》治愈系 UI 字体槽位说明（Phase 3 / Step 3A）
================================================================

本目录是「圆润中文字体」的预留槽位。当前 UI 使用 CozyUiTheme.GetCozyFont() 的
OS 圆体回退链（YouYuan → PingFang SC → HarmonyOS Sans SC → Microsoft YaHei UI
→ Microsoft YaHei → Noto Sans CJK SC → Arial），无需任何额外配置即可正常显示。

美术后续接入正式字体的步骤（全程零代码改动）
----------------------------------------------------------------
1. 把圆润中文字体的 TTF / OTF 文件直接拖进本目录：
       Assets/_Project/Art/Fonts/
   例如：CozyRoundSC-Regular.ttf、CozyRoundSC-Bold.ttf

2. 打开（或让 TuanTuanThumbnailBaker 菜单
   「TuanTuanTown/Art/Bake UI Thumbnails」自动创建）图标集配置：
       Assets/_Project/ScriptableObjects/CozyUiIconSet.asset

3. 在 Inspector 的「Font Override (Optional)」分组里，把
   「Override Font」槽位绑定为刚才导入的字体资源。

4. 完成。所有通过 CozyUiTheme 工厂（MakePanel / MakeCard / MakePill /
   MakeCircleBadge / MakeButton / MakeCloseButton / MakeLabel ...）创建的
   Text 组件都会自动使用该字体，无需修改任何代码或 Prefab。

备注
----------------------------------------------------------------
* 槽位为空时不会报错，会自动回退到 OS 圆体字体链。
* 字体需为「动态字体 / Dynamic Font」可用形式（TTF/OTF 均可）。
* 建议同时提供 Regular 与 Bold 两个字重；CozyUiTheme 的标题样式使用 Bold。
* 如果后续需要多字重切换，可在 CozyUiIconSetSO 中扩展字段，
  CozyUiTheme.GetCozyFont(iconSet) 会优先读取 overrideFont。
