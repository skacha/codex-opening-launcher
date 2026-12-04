# Codex 开场动画启动器

Windows 本地启动器：自动播放开场，再在同一显示器进入最大化的 Codex。支持任务栏入口、英文机械语音、BGM、图片和视频，旧档案主题仍可保留授权交互。

## 当前分支：原仓库动画接入

当前任务栏启动入口播放 [Dragon Codex Boot](https://github.com/yushua0808-cpu/dragon-codex-boot) 随附动画的本地增强版，3840×2160、24 fps、约 14.1 秒。原片为 1080p；增强版改善线条和压缩噪声，角色、运镜、转场及时序沿用原版，不等于原生 4K 素材。末段界面的中文和代码另用真实字体重排并跟踪面板平面，不依赖超分辨率猜测字形。此前自制的空间动画保留为历史素材，已退出默认播放路径。

原视频已有完整音轨，当前保留原配乐和音效，叠加用户确认的三句英文机械播报：“Welcome to Codex. Initializing systems.”、“Systems synchronized.”、“All systems are online and at your service.”。按用户要求，原配乐保持单位增益，不随播报压低；只对人声控制峰值。末句分为两个完整短句合成，在 online 与 And 之间停顿 0.4 秒，And at your service 内部保持连续，And 仍对齐光波首次扩散。[连贯性修复](docs/末句停顿连贯性修复.md)。原有首尾渐变保留。原生播放器播放配套 PCM，失败时回退 MP4 内相同内容的 AAC 音轨；不改变系统总音量。[时间安排、混音与回滚](docs/倾斜界面与英文播报.md)。

启动视频覆盖目标显示器完整范围并保持比例。收到视频实际结束事件后才启动 Codex；Codex 在同屏按工作区最大化，等待末帧期间不重播。Esc 跳过，Alt+F4 取消。预览不启动或移动 Codex。

自动全屏启动先在屏幕外初始化播放器，收到首帧呈现通知后才显示全屏窗口，封面仅作 80 ms 交接；不再显示约一秒的静态准备白屏。浏览器仍有后台初始化时间。[原因、计时与回滚](docs/首帧准备与完成播报.md)。

媒体按原仓库独立说明使用，不把其媒体视为 MIT 素材。本机安装文件位于 `assets/upstream-cinema/`，不提交这些媒体或提取封面。新环境可导入固定版本：

```powershell
.\import-upstream-cinema.ps1 -Ffmpeg 'D:\Tools\ffmpeg.exe'
.\enhance-cinema-4k.ps1 -Ffmpeg 'D:\Tools\ffmpeg.exe' -Upscaler 'F:\Tools\realesrgan-ncnn-vulkan.exe'
.\repair-cinema-text.ps1 -Python 'F:\Tools\python.exe' -Ffmpeg 'D:\Tools\ffmpeg.exe'
.\apply-cinema-narration.ps1 -Ffmpeg 'D:\Tools\ffmpeg.exe'
.\build.ps1
.\CodexOpening.exe --preview --windowed
.\verify-cinema.ps1 -Report artifacts\upstream-display2.report.json
```

导入脚本校验上游视频 SHA-256，保留画面码流，只处理原音轨。已有本地原片可传 `-Source`。4K 增强工具、画面对比和验证见 [4K 清晰增强](docs/原片4K清晰增强.md)。来源、绝对路径、验证与回滚见 [原版动画接入](docs/原版动画与声音接入.md)；[原媒体说明](assets/cinema/UPSTREAM-MEDIA-NOTICE.md) 随本地媒体保留。

工作区、终端及右下状态从 9 秒起按原片页脚锚点跟随重绘，清除重复字并与图标一起移动；末尾转场继续共用界面相机。[页脚跟随修复](docs/页脚文字跟随修复.md)。当前 9.0 秒起的倾斜、稳定展示及放大阶段使用真实字体重绘界面文字，制作依赖及修复范围见 [视频界面文字修复](docs/视频界面文字修复.md) 和 [倾斜段补齐](docs/倾斜界面与英文播报.md)。末尾 12.5 秒起，界面文字和控件共用连续缩放矩阵，消除字号跳动、重复提示与页脚漂移；and at your service 对齐首次光波扩散。[末尾修复与光波对齐](docs/末尾过渡稳定与光波对齐.md)。前段运动中的远处代码面板属于原视频背景纹理，未作逐字重建。

## 历史档案主题
当前分支 `feat/bilibili-codex-boot` 已按用户提供的 [参考视频](https://www.bilibili.com/pt/video/BV1dppy6yEC9/) 与截图移植原版界面，使用 [6shenhonghong9/dsh-startup-screen](https://github.com/6shenhonghong9/dsh-startup-screen) 的网页绘制器，而非此前的 WPF 风格改编。保留原版布局、字体、逐字显现、标识组装、两步授权、核验圆环和色散揭幕，将品牌与标识替换为 Codex，并按用户提供的龙娘三视图替换对应配色。

![Codex 原版接入与龙娘配色](docs/previews/reference-request.png)

[完整有声预览](docs/previews/reference-codex-preview.mp4) · [核验页排版](docs/previews/reference-verify.png) · [原版移植与配色验证](docs/原版移植与龙娘配色.md) · [第三方说明](THIRD_PARTY_NOTICES.md)

## 构建与启动

需要 Windows、已安装的 Windows 商店版 Codex、.NET Framework 4.6.2 或以上与 Microsoft Edge WebView2 Runtime。本机已有所需运行时。第一次构建会从微软官方 NuGet 源下载固定版本 WebView2 SDK；下载包、依赖缓存与网页运行配置均保存在项目所在磁盘。

```powershell
git clone --branch feat/dragon-cinema git@github.com:skacha/codex-opening-launcher.git
cd codex-opening-launcher
Copy-Item settings.example.json settings.json
.\enhance-cinema-4k.ps1 -Ffmpeg 'D:\Tools\ffmpeg.exe' -Upscaler 'F:\Tools\realesrgan-ncnn-vulkan.exe'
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
