# 第三方来源与许可

## ChatGPT 启动图标

- 白色 Blossom 取自 [OpenAI 官方品牌页](https://openai.com/brand/) 的 SVG，保存提取后的单个核心路径为 `assets/cinema-webgl/chatgpt-blossom.svg`；紫白底板、光环与画面光标由本项目自行绘制。核心路径未变形，来源和使用位置见 `docs/副屏修复与轻屈膝启动.md`。
- OpenAI / ChatGPT 标识属于 OpenAI。本项目是个人启动画面，不表示官方提供或认可；本项目代码许可不等于该标识的权利许可。
- 最新轻屈膝彩色立绘与配套深度图由内置 imagegen 编辑生成，最终提示词见上述说明；未采用高抬膝中间图。
- 当前成片使用内置 imagegen 清理细节后的 `assets/dragon/dragon-clean-colored-v4.png`，实际尺寸为 1024×1536。完整编辑提示词与当时的透明边缘处理见 `docs/成片播放与清晰度修复.md`；该文中的浮雕和深度图方案已停用。
- 最终平面版仅使用上述完整彩色 PNG，已停止深度图和三维重建的使用，没有把研究阶段下载的 VRM 模型或三维工具放入发行内容。最终构图与验证见 `docs/平面原画与无畸变验证.md`。

## three.js 三维场景

- 官方项目：https://github.com/mrdoob/three.js ，使用 npm 官方 `three@0.187.0` 发布包。
- 运行与导出使用本地 `assets/vendor/three/three.module.js`、`three.core.js` 和 `CSS3DRenderer.js`；后者仅将模块入口改为同目录本地引用。
- 代码许可 MIT，完整副本为 `assets/vendor/three/LICENSE`。保留原有版权与注释。
- 本项目自行编写舞台、相机路径与平面人物构图。早期角色深度浮雕已停用，研究过的第三方角色模型未加入当前动画；深度图的历史说明见 `docs/三维环绕与彩色角色.md`。

## Dragon Codex Boot 参考

- 参考仓库：https://github.com/yushua0808-cpu/dragon-codex-boot
- 查阅提交：`c63a203e5857e85fb3c8a9891eddb570e7a27b54`。
- 参考其视频屏幕关键帧、DWM 实时缩略图交接思路及对应 API 使用；代码许可 MIT，副本保存为 `assets/cinema/UPSTREAM-LICENSE.txt`。
- 用户明确选择重新制作画面。最终 `assets/cinema/startup.mp4` 是本项目 `assets/cinema-webgl/` 自行编写的三维场景导出，旧二维源文件在 `assets/cinema-scene/`，不包含参考仓库的视频、视频帧或原音轨。参考视频只保存在 Git 忽略的本机研究目录。
- 新环境背景由内置 imagegen 生成；人物沿用本项目已有用户参考衍生素材。配乐与三段英文机械语音来自本项目已有合成素材。生成提示词、素材路径、验证和回滚见 `docs/原创龙娘空间启动.md`。
- 最新光脚悬浮立绘及配套深度图由内置 imagegen 编辑生成；新配乐由本项目 `GrandScoreSynth.cs` 程序合成，未复制参考视频音轨或现成影视旋律。生成提示词与最终路径见 `docs/自动播放悬浮光脚与配乐.md`。

## DSH 原版开场界面

- 项目：[6shenhonghong9/dsh-startup-screen](https://github.com/6shenhonghong9/dsh-startup-screen)
- 原作者：沈宏宏。
- 移植版本：`4a2cfe6`，该版本位于参考视频发表前的历史中。
- 许可：MIT，全文保存在 `assets/reference-boot/LICENSE`。
- 使用文件：原版 `lib/splash.css` 与 `lib/splash.js`。

原版动画保留；CSS 基础重置选择器改用 `:where()`，避免覆盖布局间距，其他排版修正在本项目 `codex-layout.css` 实现。脚本新增 Codex 宿主接入钩子。品牌替换、标识替换、实际语音播放、原生窗口衔接和龙娘配色在本项目的适配层实现。上游原有的鲸鱼路径仍属于带许可的来源文件，实际展示容器在适配时替换为 Codex 终端符号。

上游第三方人声与音效文件未复制；当前六段语音由本机英文系统声线和本项目机械处理生成，BGM 由本项目合成。原版无素材界面音效使用其代码合成路径。

## Microsoft WebView2 SDK

- 官方包：`Microsoft.Web.WebView2`，版本 `1.0.3650.58`。
- 下载源：微软官方 NuGet 包源。
- 包 SHA-256：`911A472128C82AC8BAA0C486C23342CC9DD6E7DC50D754E676726642CA065C60`。
- 许可全文保存在 `assets/reference-boot/WEBVIEW2-LICENSE.txt`。

SDK DLL 在构建时还原，不直接提交仓库。运行需要电脑已有 WebView2 Runtime，不会修改 Codex 商店包。

龙娘成片播放使用 SDK 提供的 `WebView2CompositionControl`，页面为本项目编写的本地 HTML 视频播放器；没有将三维导出场景放入启动播放路径。组合控件与 DWM 实时画面交接保留原生层级。

## 角色配色与背景参考

黑、淡紫、银白来自用户在本聊天提供的龙娘三视图的颜色区域取样。根据用户后续加入角色背景的要求，使用内置 imagegen 将三视图中的正面角色整理为透明 PNG，保存为 `assets/dragon/dragon-front-v1.png`，用于线稿到上色的背景过渡。原始三视图不上传。完整编辑提示词与素材说明见 `assets/dragon/生成说明.md`；上游 DSH 的 MIT 许可不代表这张用户提供的角色参考图的许可。
