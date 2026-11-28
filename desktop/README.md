# Windows 原生桌宠源码

面向 Windows 10/11，使用 C# 5 以内语法与 .NET Framework 4 的 WinForms、System.Drawing、System.Web.Extensions。实现代码自行编写，只参考 BongoCat 的事件驱动分层动作思路，未复制第三方源码或引入第三方依赖。

## 构建

在 Windows 双击 [build-windows.cmd](build-windows.cmd)，或在命令提示符运行它。脚本使用系统 .NET Framework 4.x 的 csc，嵌入 [deepseek-chan.ico](deepseek-chan.ico) 和 [app.manifest](app.manifest)，输出到项目的 `dist/WhaleGirl/`，并复制项目 `skins/` 下的素材。源码为 UTF-8，构建脚本显式设置编译代码页。

Mono 的编译参数可使用 `-target:winexe -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.Web.Extensions.dll`，并包含此目录全部 `.cs` 文件；发行构建应同时嵌入图标和 manifest。Mono 上的编译或纯逻辑测试不代表 Windows 桌面行为已验证。

保持 `skins/deepseek-chan/` 和 `skins/whale-girl/` 的配置与十张图层 PNG 在 EXE 旁的同名目录。新安装默认使用 Deepseek Chan；已保存且可加载的皮肤选择会保留。启动时若所选皮肤无法加载，会依次尝试 `deepseek-chan`、兼容皮肤 `whale-girl`，并提示切换原因。所有图层 PNG 必须是真正的 640×640 PNG，共用同一透明画布坐标。其他皮肤放在 EXE 旁 `skins/` 的直接子目录，通过托盘切换。图层文件可使用皮肤内子目录，禁止绝对路径、上级路径、冒号、末尾点/空格和重解析点。

Deepseek Chan 图层根据用户提供的角色参考图整理、裁切及调整，参考美术保留原作者权利，不属于项目 MIT 代码许可；不能将这些美术统称为项目原创。该皮肤目录中的正面、侧面、背面和唱歌整姿 PNG 为补充素材，当前桌面动画仍使用十个标准图层。

## 操作

- 默认大小 320×320，左键拖动可见部分；右键角色或通知区域图标打开设置。
- Ctrl+Alt+W 切换鼠标穿透；双击托盘可以关闭穿透并把桌宠移回主屏。快捷键冲突时会明确提示，启动时也会撤销已保存的穿透状态。
- Ctrl+Alt+P 暂停/恢复按键跟随。暂停只停止按键反应，呼吸和眨眼仍保留。
- 托盘提供 240/320/400 像素、65/85/100% 透明度、置顶、特效、声音、换肤、重置与退出。
- 左侧键区驱动左手，右侧键区、常用标点、编辑键和小键盘驱动右手。空格驱动双手与泡泡，回车驱动双手、开心表情和水花。按压状态持续约 110ms；UI 定时器间隔 33ms。
- 主动表现（托盘可整体关闭，设置项 `LivelyEnabled`）：角色朝鼠标方向轻微倾斜和平移；鼠标停在头部区域时短暂开心。停止按键 15 秒进入张望（鼠标静止时自行左右看），60 秒进入犯困（呼吸变慢、眨眼变长、头部下沉），150 秒入睡（闭眼、头顶冒 z）；再次按键时醒来并冒出感叹号。打盹计时只使用最近一次按键的时间，不记录键位。暂停跟随时不进入打盹。
- 拖拽惯性：抓起时双手离开键盘并被轻轻提起，拖动中身体滞后于窗口并随方向倾斜，松手后回弹并在落地时压扁一次。
- 声音默认关闭。开启后使用本地内存合成的短提示音，不依赖音频文件。托盘“音量”提供小、中、大三档（设置项 `VolumePercent`，默认中）。音色只在用户主动操作时播放：普通按键为轻柔短音，空格为泡泡声，回车为上行双音，抓起桌宠时短促惊叫，松手落地为低沉轻响；在托盘开启声音或切换音量时用一声轻快的双音作为试听。同类按键音连续触发时最短间隔 70ms。打盹、入睡、醒来和鼠标悬停都只有画面表现，不出声，避免在用户没有操作时突然响。音频设备不可用时自动关闭声音并在托盘提示。
- 设置保存在 `%LOCALAPPDATA%/WhaleGirl/settings.json`。只保存位置和功能选项；不保存按键、文本、输入记录或统计数据。

## 源码结构与静态复核

- [Program.cs](Program.cs)：STA 消息循环、按登录会话隔离的单实例 Mutex、DPI 初始化及顶层退出清理。
- [NativeMethods.cs](NativeMethods.cs)：Win32 声明。句柄均使用 IntPtr，Get/SetWindowLongPtr 按进程位数分派，BLENDFUNCTION 为四个单字节字段。
- [LayeredSurface.cs](LayeredSurface.cs)：自顶向下的 32bpp DIB，与 Format32bppPArgb Bitmap 共享像素内存。stride 为 `width * 4`，640 画布到物理输出像素的比例为 `displaySize / 640f`。提交的窗口尺寸、源起点、DIB 与目标坐标使用同一像素单位。透明度只通过 SourceConstantAlpha 设置，不调用 Form.Opacity、TransparencyKey 或 SetLayeredWindowAttributes。
- [KeyboardHook.cs](KeyboardHook.cs)：委托作为字段强引用；窗体显示后在拥有消息循环的 UI 线程安装钩子。回调只做 VK 分类和 Interlocked 计数，不翻译或保留字符，不执行文件/网络/声音/绘图/UI 操作；异常路径仍然调用 CallNextHookEx。
- [Skin.cs](Skin.cs)：JavaScriptSerializer 配置解析、路径约束、十个图层和实际 PNG 尺寸验证。全部解码到自有位图后关闭流；失败时释放已加载部分。换肤先完整加载再替换，失败保留原皮肤。
- [Settings.cs](Settings.cs)：默认值、范围归一化、同目录临时文件加原子替换；写入失败提示且不丢弃已有设置。
- [PetForm.cs](PetForm.cs)、[TrayMenu.cs](TrayMenu.cs)、[PetAnimation.cs](PetAnimation.cs)：无焦点分层工具窗口、拖拽、越界归位、热键、托盘与动画。没有在窗体句柄建立前 Invoke 的路径。
- [SoundFeedback.cs](SoundFeedback.cs)：按事件合成六种内存 WAV（按键、空格、回车、试听、惊吓、落地），首次播放时才创建；播放与加载只发生在 UI 线程，调整音量时重建缓存，并在退出时停止和释放。

渲染缓冲区只在尺寸改变或显式故障恢复时重建。每次提交借用的屏幕 DC 都在 finally 中归还。释放顺序为 Graphics、包装 DIB 的 Bitmap、将原位图选回 DC、DeleteObject(DIB)、DeleteDC。皮肤位图、粒子绘图 Pen/Brush、托盘图标、菜单、声音、Timer、hook、hotkeys 和 Mutex 都有对应的退出或作用域释放路径。

## 待 Windows 实机验证

这些项目需要 Windows 真机，静态复核不能替代：

- Windows 10/11、x86/x64 进程运行；100/125/150/200% DPI 和混合 DPI 多显示器下三个输出尺寸准确，边缘无黑边、硬边或不正确的半透明。
- 在编辑器持续输入时桌宠不抢焦点，正常字母/标点/小键盘、长按、空格、回车、左右手和表情切换正确；暂停及恢复正常，输入未被吞掉。
- 可见像素拖动、全透明像素命中、穿透开关和 Ctrl+Alt+W 救回；Ctrl+Alt+P 与占用同快捷键的程序冲突提示。
- 主动表现与拖拽惯性：倾斜和压扁后图层边缘无黑边或裁切；朝鼠标倾斜的幅度合适；打盹与醒来时机正确，暂停跟随或关闭“主动表现”后完全停止；字体轮廓绘制的 z 和感叹号正常显示，字体不可用时不影响动画。
- 负坐标副屏、任务栏位置变化、拔除副屏、缩小分辨率和重新启动后的越界恢复；睡眠恢复后动画继续。
- 托盘所有菜单状态和重启持久化；新增皮肤被发现、换肤失败保留原皮肤、缺失素材和损坏配置出现明确提示。
- 首次提示在系统通知策略下的显示；单实例重复启动；声音默认关闭，手动开启后各事件音色正确、三档音量可辨且被记住，退出后停止；没有任何音效在用户未操作时自行播放。
- 反复切换尺寸和皮肤后观察任务管理器的 GDI 对象数量保持稳定；退出后托盘图标、键盘钩子、快捷键占用和进程全部释放。
