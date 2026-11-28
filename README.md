# Deepseek Chan · 小鲸键盘桌宠

Windows 10 / 11 透明桌面陪伴程序。当前默认形象按用户提供的 Deepseek Chan 设定图制作：蓝色渐变长发、女仆蕾丝头饰、鲸鳍耳饰、鲸鱼围裙和小皮鞋。图像全部在本地裁切、抠图、拆分表情和手臂，没有调用图像生成服务。原来的蓝白鲸鱼帽皮肤保留为可选项。

## 直接使用

### 下载成品

- [Windows 便携桌宠（完整 ZIP）](downloads/WhaleGirl-Windows.zip)：下载后完整解压，运行其中的 `WhaleGirl.exe`。
- [离线互动预览（HTML）](downloads/WhaleGirl-preview.html)：手机或电脑浏览器均可直接打开，无需安装。

Windows 便携包内含程序和两套皮肤素材；请完整解压，不要只复制 EXE。

1. 将 `WhaleGirl-Windows.zip` **完整解压**到一个文件夹，双击其中的 `WhaleGirl.exe`。
2. 首次启动使用新版 Deepseek Chan 皮肤，出现在主屏右下角，通知区域有托盘图标。
3. 在记事本、浏览器或编辑器输入：左侧字母驱动左手，右侧字母驱动右手，空格双手敲击并冒泡泡，回车双手敲击并露出笑脸。静置会呼吸和眨眼。
4. 按住桌宠拖动；右键桌宠或托盘可暂停、缩放、调整透明度、切换置顶、鼠标穿透、特效、声音、皮肤及退出。双击桌宠会打招呼。

### 互动表现

- **朝向鼠标**：她会轻微朝鼠标指针倾斜。鼠标停在她头部附近时露出笑脸。
- **打盹**：停止按键 15 秒后她会张望，60 秒后犯困（呼吸变慢、眨眼变长），150 秒后入睡并冒出 z。按任意键即醒来。
- **拖拽惯性**：抓起时双手离开键盘，拖动中身体随方向倾斜，松手后回弹并在落地时轻压一下。
- **声音**：默认关闭，开启后按事件区分音色——普通按键、空格（泡泡声）、回车（上行双音）、抓起和落地。托盘“音量”有小、中、大三档。声音只在操作时播放，打盹和鼠标悬停不出声。
- 以上主动表现可在托盘用“主动表现（目光 / 打盹 / 惯性）”一键关闭。打盹计时只使用最近一次按键的时间，程序不记录任何按键内容。

升级用户如果已经保存旧皮肤，程序会保留原选择。通过托盘“更换皮肤 → Deepseek Chan · 小鲸”即可换成新形象。已选皮肤不可用时按“新版 → 旧版”回退。不要只复制 EXE，两个皮肤目录及全部 PNG 需随程序一起保留。

声音默认关闭。程序只把按键归类为左右手、空格或回车动作，不保存输入文本、不读取剪贴板、不联网、不自动设置开机启动。按键监听依赖 Windows 消息钩子，系统安全桌面和部分高权限或独占软件需要实机确认。

### 快捷键

| 快捷键 | 功能 |
| --- | --- |
| Ctrl + Alt + W | 切换鼠标穿透；穿透后可用它恢复拖动和右键 |
| Ctrl + Alt + P | 暂停 / 恢复键盘跟随 |

快捷键被其他软件占用时仍可用托盘菜单。重复启动会提示已有实例。设置仍保存在 `%LOCALAPPDATA%\WhaleGirl\settings.json`，包含位置、大小和开关，不包含输入记录；换显示器后越界位置会归位。

## 手机或电脑先看预览

直接打开 `WhaleGirl-preview.html`，无需服务器、安装或联网。可播放敲键盘演示、输入文字或点击虚拟按键，检查双手、空格泡泡、回车笑脸、眨眼和暂停。页面另外提供正面、侧面、背面、唱歌四个原图姿势，可切回键盘跟随；实际按键也会恢复动作模式。

网页响应范围是当前页面。切到其他软件继续跟随输入需要上面的 Windows 程序。侧面、背面和唱歌是从设定图提取的静态姿势，当前只用于预览展示，不代表已制作行走或唱歌骨骼动画。敲击计数只在内存中，次/分按最近十秒输入折算。

## 皮肤接口

每个皮肤占 EXE 旁 `skins/` 下的一个目录。新默认皮肤为 `skins/deepseek-chan/`，旧皮肤为 `skins/whale-girl/`。原生宿主与网页预览共用同套 640×640 透明 PNG。

```text
skins/deepseek-chan/
  skin.json
  body.png         原图透明角色
  tail.png         兼容接口的透明尾巴层；原角色尾部已包含在 body 中
  face.png         原图中性表情
  blink.png        局部闭眼表情
  happy.png        局部笑脸
  keyboard.png     新绘制的小键盘
  left-up.png      左手抬起
  left-down.png    左手敲下
  right-up.png     右手抬起
  right-down.png   右手敲下
  front.png        正面静态姿势
  side.png         侧面静态姿势
  back.png         背面静态姿势
  singing.png      唱歌静态姿势
  ARTWORK.txt      参考插画来源和处理说明
```

绘制顺序是 `tail → body → face/blink/happy → keyboard → leftUp/leftDown → rightUp/rightDown`。配置不接受绝对路径、越界路径、缺失图层、错误尺寸或伪装 PNG。皮肤只有数据和图片，不运行脚本。

新版把原图中的两臂从肩部锚定延展到小键盘上，敲击时切换独立透明手臂层；表情只替换眼部或嘴部，保持原头发和脸型。白色蕾丝、围裙与袜子通过背景连通抠图保留，设定图脚下的印刷投影已移除。提供的是 PNG 分层动作，没有 Live2D 或三维骨骼。

## BongoCat 兼容与来源

另有 `WhaleGirl-BongoCat-skin.zip`，匹配 [kuroni/bongocat-osu](https://github.com/kuroni/bongocat-osu) 的 `mode=5` PNG 自定义皮肤接口，需要上游软件，安装方式见 `integrations/bongocat-osu/README.zh-CN.md`。本项目根据实际固定 612×352 画布适配图层，背景与独立左右手可分别显示。

[ayangweb/BongoCat](https://github.com/ayangweb/BongoCat) 的当前 Model3 格式需要真实 `.moc3`，本 PNG 包不作为其 Live2D 模型。原生 Windows 便携宿主由本项目编写，使用 WinForms、Win32 键盘钩子与逐像素透明窗口，不需要 Electron、Python 或 Live2D 运行时。它是独立桌面程序及配套皮肤，没有修改 DSH。

## 开发与复现

```text
desktop/                    Windows C# 源码、图标、本机编译脚本
references/                 用户提供的原图及未缩放表情部件
skins/deepseek-chan/         新版 PNG 图层、静态姿势及处理元数据
skins/whale-girl/            旧版原创 SVG / PNG
web/                        单文件离线预览源文件
integrations/               BongoCat PNG 格式适配
tools/                      素材处理、构建、测试、打包
dist/                       构建产物与验证截图
```

```bash
python3 tools/prepare_reference_skin.py
python3 tools/test_reference_skin.py
python3 tools/build_web.py
python3 integrations/bongocat-osu/build_bongocat_skin.py
python3 tools/animate_preview.py
python3 tools/build_release.py
npm test
python3 tools/test_release.py
```

素材处理依赖 Pillow 和 CairoSVG；运行桌宠无需 Python。Windows 本机编译可运行 `desktop/build-windows.cmd`；Linux 交叉编译使用 Mono `mcs`。原始参考保存在 `references/deepseek-chan-reference.jpg`，构建脚本不依赖会话附件位置。旧版素材可用 `tools/draw_skin.py` 单独重绘。

构建环境是 Android 上的 Linux，Windows EXE 已交叉编译，核心数据与浏览器交互已验证；全局钩子、透明桌面、托盘、穿透和多屏 DPI 尚需在 Windows 实机确认，详见 `VERIFICATION.md`。

## 插画与代码许可

参考设定图由用户在本会话提供，图中可见署名 `@namemily2050`，未独立核实作者身份。原图、由其拆出的角色 PNG、图标和预览保留原权利，不归入项目 MIT 软件许可。软件代码、新绘制键盘和旧版原创素材按 `LICENSE`；来源记录见 `SOURCES.md` 和各皮肤说明。该程序不是 DeepSeek 官方产品。
