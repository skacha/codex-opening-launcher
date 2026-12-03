# Codex 开场动画启动器

Windows 本地启动器：自动播放开场，再在同一显示器进入最大化的 Codex。支持任务栏入口、英文机械语音、BGM、图片和视频，旧档案主题仍可保留授权交互。

## 当前分支：原创龙娘空间版

最新首屏已换为紫白 ChatGPT 图标，画面光标自动按压后扩散光环并进入角色演出；取消 AWAKEN 大标题。角色改为低幅度轻屈膝悬浮，增加分区体积并自然跟随镜头转向；音乐有 1.6 秒渐入、2.4 秒渐出。针对屏幕 2 已复现的黑色破面，仅启动视频窗口改用软件合成，保留 Codex 主窗口与系统最大化行为。[副屏修复、角色姿态、提示词与完整验证](docs/副屏修复与轻屈膝启动.md)。

当前画面已换为本地 three.js 三维场景：相机沿约 76° 弧线绕过角色，再飞向三维工作屏；地台、环轨、半透明面板共用同一透视相机。角色使用彩色原画和深度图生成有前后表面及侧壁的浮雕网格，保留紫白服饰、淡紫眼睛和肤色。灰度图仅计算体积，不用于最终上色。[三维环绕、素材生成与验证说明](docs/三维环绕与彩色角色.md)。

`feat/dragon-cinema` 参照 [Dragon Codex Boot](https://github.com/yushua0808-cpu/dragon-codex-boot) 的空间演出与屏幕展开衔接，重新制作本项目自己的画面：白紫观测空间、龙娘唤醒、悬浮面板、粒子、角色退场与工作区展开。没有沿用上游视频或原音轨。

角色是原画衍生的深度浮雕，不是完整骨骼模型，也没有背面肖像或行走动作。当前动画源代码为 `assets/cinema-webgl/`，旧二维空间源文件保留在 `assets/cinema-scene/`。视频为 `assets/cinema/startup.mp4`：按 60Hz 固定时刻逐帧渲染 864 张 3840×2160 无损 PNG，再编码为 4K/60fps 有声视频；原画纹理仍受原始素材细节限制。

开头使用视频同源封面，自动开始后一直保留到视频首帧开始推进，再交叉淡出。角色换为彩色光脚悬浮姿态，双脚自然放松下垂并保持高低差，身体缓慢浮沉，裙摆与地台留出距离；环轨、六个透视面板与粒子共用三维相机。

正式接入使用目标屏的系统工作区，Codex 保持系统最大化，不再强行恢复普通窗口并扩大客户区；DWM 交接最终对齐工作区，保留任务栏空间。

运行 `CodexOpening.exe` 后自动播放约 14.4 秒，无需点击开始；Esc 跳过，Alt+F4 关闭取消。11.3 秒处人物演出结束，才提交应用启动请求。应用尚未就绪时暂停视频和声音等待，保持同屏遮罩；12.7 秒起用 DWM 实时画面衔接放大的屏幕。预览模式不会启动或移动 Codex。原有档案版与通用图片、视频模式保留，可以在设置中切换。

本机配置为 `Mode=dragon`、`ConfirmRequired=false`，主音量 100%，原任务栏入口继续有效。保留三段英文机械语音，新增原创管弦与合唱风格合成配乐；原生启动优先播放配套 PCM 音轨，失败回退视频原音轨，通过设置页的 **Video / Dragon cinema master volume** 调整总音量。设备诊断只修复本进程被静音或近零的会话，不改变系统总音量。[自动播放、光脚悬浮、声音与窗口验证](docs/自动播放悬浮光脚与配乐.md)。

```powershell
# 预览，不操作 Codex
.\CodexOpening.exe --preview --windowed
# 重新导出原创空间动画
.\render-motion.ps1 -Dragon -Name astral-dragon -DurationSeconds 14.4 -FrameRate 60 -Audio
Copy-Item artifacts\astral-dragon-preview.mp4 assets\cinema\startup.mp4
Copy-Item artifacts\astral-dragon-preview-recording\soundtrack.wav assets\cinema\soundtrack.wav
```

[原创分镜、验证、素材提示词与绝对路径](docs/原创龙娘空间启动.md) · [预览视频](assets/cinema/startup.mp4)。以下为原档案版的说明，原分支 `feat/bilibili-codex-boot` 保留该版本。

当前分支 `feat/bilibili-codex-boot` 已按用户提供的 [参考视频](https://www.bilibili.com/pt/video/BV1dppy6yEC9/) 与截图移植原版界面，使用 [6shenhonghong9/dsh-startup-screen](https://github.com/6shenhonghong9/dsh-startup-screen) 的网页绘制器，而非此前的 WPF 风格改编。保留原版布局、字体、逐字显现、标识组装、两步授权、核验圆环和色散揭幕，将品牌与标识替换为 Codex，并按用户提供的龙娘三视图替换对应配色。

![Codex 原版接入与龙娘配色](docs/previews/reference-request.png)

[完整有声预览](docs/previews/reference-codex-preview.mp4) · [核验页排版](docs/previews/reference-verify.png) · [原版移植与配色验证](docs/原版移植与龙娘配色.md) · [第三方说明](THIRD_PARTY_NOTICES.md)

## 构建与启动

需要 Windows、已安装的 Windows 商店版 Codex、.NET Framework 4.6.2 或以上与 Microsoft Edge WebView2 Runtime。本机已有所需运行时。第一次构建会从微软官方 NuGet 源下载固定版本 WebView2 SDK；下载包、依赖缓存与网页运行配置均保存在项目所在磁盘。

```powershell
git clone --branch feat/bilibili-codex-boot git@github.com:skacha/codex-opening-launcher.git
cd codex-opening-launcher
Copy-Item settings.example.json settings.json
.\build.ps1
.\CodexOpening.exe --preview --windowed
```

构建会生成 `CodexOpening.exe`、三个 WebView2 DLL、原有背景音乐和两套本地语音素材。英文语音生成需要本机英文系统声线；本机使用 Microsoft Zira，并使用机械调制、短延迟叠声和动态压缩，保留基础电平额外提高 10% 的处理。

确认预览后运行 `install.ps1` 创建桌面入口并准备任务栏快捷方式，按脚本提示将生成的 `Codex.lnk` 固定到任务栏。本机已有任务栏入口，目标为 `F:\Codex\Projects\codex-opening-launcher\CodexOpening.exe`，本次构建后即可使用新版。

应用已经运行时，点击其运行窗口图标用于切换窗口；只有指定的动画启动入口会重播开场。深层链接、内部刷新和新建会话不会重播。

## 原版播放流程

画面按最新截图恢复中英双语，语音使用英文；本次不再沿用上一版全英文大标题和新增的终端仪表。

1. 黑幕 Codex 标识、扫光与洗白。
2. 暖灰白档案底板、左上三行品牌和页脚滑入。
3. **需要访问许可 / ACCESS PERMISSION REQUIRED**：点击“授予访问权限”，或按 Enter / Space。
4. **身份资料确认 / IDENTITY VERIFICATION**：核对原版演出资料，再点击“确认身份”，或按 Enter / Space。
5. 自动播放接收访问需求、读取权限、核验通过和欢迎页。
6. 欢迎语播完并完成原版色散揭幕后，才提交 Codex 启动请求并同屏接入。

身份名称 JOYCE MOORE、编号 0087、等级 3 为上游原版演出资料，保留用于画面还原，不是账号认证或真实权限检查。正常完整播放约 25 秒，人工停留时间另计。原版的两次确认取代此前仅在结尾出现的 ENTER CODEX 确认页。

右上角 SKIP 和 Esc 跳过开场并进入 Codex；关闭窗口则取消启动并恢复原有窗口。`--preview` 不启动 Codex；`--auto-confirm` 用于回归测试自动越过两步授权。设置仍可通过 `CodexOpening.exe --settings` 或本机“开场设置”入口打开，主题名称为 **Codex · Original sequence**。

现有 `Mode=eva` 配置键保留以兼容旧设置。正常原版主题按实际语音完成情况推进，不用固定总秒数截断；小于 15 的旧短时长配置仍用于关闭完整语音并快速预览。

## 龙娘配色

从用户提供的龙娘三视图中，对深色轮廓、服装淡紫阴影和银白区域分组取样：

| 位置 | 新颜色 |
| --- | --- |
| 原强调色：时钟、阶段条、声纹、准星小点、按钮光圈 | 淡紫 `#C4BBDB` |
| 原蓝色光晕与一层色散 | 淡紫 `#C4BBDB` |
| 另一层色散、银白高光 | 银白 `#F9F5FA` |

原版底板和留白保留。角色配色在 `codex-palette.css` 覆盖；核验页在 `codex-layout.css` 局部收紧长标题字号、字距和分隔线，圆环对实际中英文字区域保留净空，避免逐字显现时遮住首字。原版重置规则改为低优先级 `:where()`，恢复被覆盖的按钮内边距与元素间距；光标不占标题宽度，编号移至左侧资料栏，标识按实际路径居中。品牌使用易辨的字母 O，数字编号采用斜线零。原版动画时长保留。[文字与对齐检查](docs/文字与对齐检查.md)。颜色值集中在 `assets/reference-boot/palette.json`，网页适配层读取这些颜色。

右侧背景加入龙娘：授权时显出线稿，随后按启动阶段从上向下柔和上色，欢迎页形成完整紫白立绘。透明正面素材由用户提供的三视图经内置 imagegen 编辑生成，原三视图不上传。同一张 PNG 派生线稿和彩色层，保持轮廓对齐；背景不接收鼠标事件，左边与底部淡出，为正文、按钮和页脚保留留白。[素材与生成提示词](assets/dragon/生成说明.md)。

## 多屏与数据位置

启动器以鼠标所在显示器为目标；支持 `--screen 1` / `--screen 2` 指定 Windows 的 DISPLAY1 / DISPLAY2，使用物理显示器坐标和 PerMonitorV2 DPI。

动画期间暂时隐藏原有 Codex 主窗口；授权与欢迎语完成后才激活应用，再将主窗口移到动画所在显示器后关闭开场。关闭或失败时恢复原窗口。沿用 `DisplayHandoff.cs` 的主窗口筛选，排除工具窗、附属窗和子窗口。

网页以截图的约 1.58:1 比例等比放置，保留边缘黑场；字体与容器统一缩放，避免多屏 DPI 改变画面比例。网页仅映射本地 `assets/`，拦截外部导航、弹窗与外部请求，不注入宿主对象。

本机源码、程序、WebView2 配置及构建缓存均位于 `F:\Codex\Projects\codex-opening-launcher`。正式运行、截图与视频录制使用独立网页配置目录，避免同时预览时的浏览器配置冲突。

## 验证与导出

```powershell
.\test.ps1
.\CodexOpening.exe --preview --windowed --report artifacts\reference-manual.report.json
# 完成两步授权、六段语音和自动揭幕后运行
.\verify-voice.ps1 -Report artifacts\reference-manual.report.json
# 正式接入报告的同屏和启动先后验证
.\verify-handoff.ps1 -Report artifacts\reference-handoff.report.json
# 录制同一个原版网页运行时，按真实播报起点混音
.\render-motion.ps1 -Name reference-codex -DurationSeconds 26 -FrameRate 60 -Audio
```

录制器不会打开 Codex。视频使用实际网页帧与实际阶段起点，而非另一个绘制器拼画面；输出可选择 30 或 60 帧编码，抓取源帧数量取决于本机合成速度，编码会补齐帧率。MP4 不含交互，预览中的前两步自动确认。默认 FFmpeg 路径为本机 `D:\M3u8Downloader_H\ffmpeg.exe`，其他环境用 `-Ffmpeg` 指定。

## 文件与兼容

- `ReferenceBootWindow.cs`：WebView2 窗口、本地资源、语音状态、同屏接入与原版帧捕获。
- `assets/reference-boot/`：上游样式、带宿主接入钩子的原版脚本、Codex 适配层与角色配色。
- `assets/reference-voice/`：与原版六阶段对应的英文机械语音。
- `Launcher.cs`：程序入口、原有图片和视频播放、配置与设置。
- `DisplayHandoff.cs`：显示器与 Codex 主窗口接入。
- `restore-webview.ps1`：官方 SDK 固定版本和 SHA-256 校验。
- `build-reference-voice.ps1`：生成原版六阶段英文语音。
- `MotionPreview.cs`、`render-motion.ps1`：实际网页运行时视频录制与混音。

图片、视频和内置通用模式沿用既有实现。图片限制 20 MB / 3200 万像素；视频使用 Windows 解码器，8 秒未开始或连续 10 秒无进度会退出。配置损坏时使用内置默认值，不覆盖损坏文件。音乐失败会静音降级。参考动画加载失败时取消启动并恢复窗口，错误类型写入日志。

本地 `settings.json`、三个 SDK DLL、可执行文件、快捷方式、网页配置和测试报告不纳入 Git。日志位于 `%LOCALAPPDATA%\CodexOpeningLauncher\launcher.log`。

## 来源与回滚

原版来源为 `6shenhonghong9/dsh-startup-screen` 的 `4a2cfe6`，原作者沈宏宏，MIT 许可随文件保留。只移植界面代码，语音和音乐使用本项目生成的素材。详见 [第三方说明](THIRD_PARTY_NOTICES.md)。

`main` 仍保留 EVA 驾驶舱版；本分支的 `aafd420` 保留此前 WPF 浅色改编。本次构建前的源码和程序备份在 `artifacts\before-reference-port`，可恢复该目录的旧程序，或在干净工作区切换对应提交后重新构建。旧版设计文档与 `access-os-*` 预览作为历史记录保留。

`migration/` 为此前 F 盘部署的专用工具，不属于默认安装步骤。Codex 本体和数据迁移状态仍以 `F:\Codex\Migration\status.json` 为准，不能把本项目位于 F 盘视为 C 盘占用全部迁完。
