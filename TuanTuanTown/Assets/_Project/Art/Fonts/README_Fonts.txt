《团团镇》治愈系 UI 字体接入说明（Phase 3 / Step 3A）
================================================================

一、两个可选槽位
----------------------------------------------------------------
CozyUiIconSetSO 提供两个互相独立的字体槽位：

1. overrideFont（原生 Text / 回退字体）
   - 类型：UnityEngine.Font（TTF/OTF 动态字体）。
   - 留空时使用 CozyUiTheme.FallbackFontNames 的 OS 圆体链
     （YouYuan → PingFang SC → HarmonyOS Sans SC → Microsoft YaHei UI
     → Microsoft YaHei → Noto Sans CJK SC → Arial）。

2. overrideSdfFont（可选 TextMeshPro SDF 字体）
   - 类型：TMPro.TMP_FontAsset，不是原始 TTF/OTF。
   - 留空：所有标签走原生 UnityEngine.UI.Text，行为与旧版完全一致。
   - 绑定：CozyUiTheme.AddLabelText 创建 CozySdfLabel : Text，
     并在其下生成一个全拉伸、非射线检测的 TextMeshProUGUI 子对象。
     父级 Text 仍保留，现有 text / fontSize / color / alignment 等
     更新 API 可直接使用，无需修改业务代码。

二、接入 TMP SDF 字体（推荐）
----------------------------------------------------------------
1. 安装/确认 TextMeshPro 3.0.9 包。
2. 首次使用 TMP 必须先导入 TMP Essentials：
   Window > TextMeshPro > Import TMP Essential Resources
   缺少 TMP Essentials 时，TMP 设置/着色器不可用，标签会自动回退到
   原生 Text，不会显示空标签。
3. 用 Window > TextMeshPro > Font Asset Creator 生成 TMP_FontAsset：
   - Source Font File 选择圆润中文字体。
   - Character Set 选 Custom Characters 或 Unicode Range，
     务必包含项目实际用到的全部汉字、数字、标点和符号字形；
     缺字会在 TMP 中显示为方块或触发缺字警告。
   - 中文字形数量多，建议使用 1024/2048 图集、Dynamic 模式或分图集，
     并按需调整 Padding / Atlas Resolution。
4. 把生成的 TMP_FontAsset 拖到
   Assets/_Project/ScriptableObjects/CozyUiIconSet.asset
   的 “Font Override (Optional)” > “Override Sdf Font” 槽位。
5. 完成。MakeLabel / MakeButton / MakeCloseButton 等工厂创建的标签
   会自动使用 SDF 子对象；未绑定槽位的标签仍走原生 Text。

三、原生字体接入（可选）
----------------------------------------------------------------
1. 将 TTF/OTF 放入 Assets/_Project/Art/Fonts/。
2. 绑定到同一配置的 “Override Font” 槽位。
3. 该字体用于原生 Text 回退与 StyleText；请确认包含所需中文字形。

四、边界与限制
----------------------------------------------------------------
* TMP Essentials 未导入、overrideSdfFont 为空或字体资源丢失时，
  CozySdfLabel 自动回退到父级原生 Text，不报错、不显示空标签。
* 仅通过 CozyUiTheme.AddLabelText / MakeLabel 创建的标签支持 SDF；
  任意第三方 Text 不会被桥接或替换。
* 运行时只比较并同步文本、字号、对齐、颜色、裁切/换行、粗体、
  富文本和非射线状态；值未变化时不会触发 TMP 重建。
* CozySdfLabel 仅在绑定时注册 Canvas.willRenderCanvases，
  OnDisable / OnDestroy 会注销回调并清理 TMP 子对象。