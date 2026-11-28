# Deepseek Chan v1.1 验证记录

环境为 Android 上的 Linux / ARM64，Mono C# 编译器与 Playwright Chromium。目标是 Windows 10/11 的 .NET Framework 4.x AnyCPU GUI 程序。

## 原生核心与素材：通过

- 全部桌面 C# 源码使用 `mcs -warnaserror` 编译成功；新版角色图标及应用清单已嵌入，输出具有 Windows PE / CLR 结构及 GUI 子系统标记。未执行 Windows GUI。
- 通过 **276 条核心断言**：字母数字、标点与特殊键分类，空格/回车，修饰键忽略；两个真实皮肤的十个标准 PNG 图层、640×640、预乘 Alpha 和四角透明；九个可见图层，允许整合尾部的新版尾巴兼容层为空。
- 两套皮肤左右手上抬/按下图像不同；按下位置向键盘移动，距离与透明度重叠关系符合敲击动作。检查不依赖旧版固定手部坐标。
- 新安装默认新版、有效旧版/自定义选择保留；选择失效后回退新版，新版损坏/缺失再回退旧版，全部失败时明确报错。
- 原有路径和图片校验继续通过：拒绝目录越界、绝对路径、缺图层、错误尺寸及伪装 PNG 的 JPEG；图像解码后释放源文件句柄。
- 原始参考副本 SHA-256 为 `072dc90182c15f8bd56957aa0debc825b995b315a1d270a13413c18812a6871f`，与用户提供的规范化附件一致。
- 新版十个运行图层和四个姿势均为 640×640 RGBA，四角透明。白色头饰、围裙、袜子和鞋的实际取样点保持 Alpha ≥250，避免全局去白误删服饰；记录在 `skin-test-results.json`。
- 正面、侧面、背面和唱歌透明姿势，以及中性/眨眼/笑脸和动态 GIF，均已目视检查。原设定图的印刷地面投影和轮廓白边已清理。

## 离线网页检查

`tools/test_web.cjs` 覆盖 PNG 解码、左/右手、空格双手和泡泡、回车笑脸及恢复、暂停、声音/特效、缩放、场景、演示、清空与摸头。新增四个静态姿势切换、当前选择状态、返回实时和输入自动返回实时的检查。

同时检查手机触控、320–1440 像素宽度的页面溢出、系统减少动画偏好，以及不产生 HTTP 请求和浏览器脚本错误。最终结果和截图由 `dist/reports/web-test-results.json` 与同目录截图记录；交付目录另附该 JSON。

## 发布包检查

`tools/test_release.py` 对四个 ZIP 做 CRC 和安全路径检查，核对 Windows GUI EXE、两套原生皮肤的二十张运行 PNG、新版四个静态姿势、独立新版皮肤包、来源说明及源码完整性。源码包中的原始参考图哈希必须与附件一致。

BongoCat 兼容包检查 `mode=5`、固定 612×352 RGBA 画布、完整左右 QWERTY 字母数字映射，以及空格和回车同时触发两手。配置接口沿用此前核对的上游版本；当前环境没有运行上游 Windows 程序。

打包后运行该脚本，输出 `dist/reports/release-test-results.json`，只有全部断言通过才记录 `passed: true`；其中保存每个 ZIP 的实际大小与 SHA-256。交付目录包含该报告。

## 复现

```bash
python3 tools/prepare_reference_skin.py
python3 tools/test_reference_skin.py
python3 tools/build_web.py
python3 integrations/bongocat-osu/build_bongocat_skin.py
python3 tools/animate_preview.py
mcs -warnaserror -target:exe -optimize+ -main:WhaleGirl.CoreTests \
  -r:System.Windows.Forms.dll -r:System.Drawing.dll \
  -r:System.Web.Extensions.dll -r:System.Core.dll \
  -out:dist/CoreTests.exe desktop/*.cs tests/CoreTests.cs
mono dist/CoreTests.exe /path/to/deepseek-whale-pet
node tools/test_web.cjs
python3 tools/build_release.py
python3 tools/test_release.py
```

## Windows 实机边界

当前机器无法运行 Windows 桌面。透明悬浮窗口、置顶、全局键盘钩子跨应用跟随、托盘、拖动、鼠标穿透、全局热键、声音及多显示器混合 DPI 属于已实现、待 Windows 实机确认的行为。

建议在 Windows 10/11 完整解压后：启动 EXE，在记事本按左右两侧字母、空格和回车，拖动，开启穿透后用 Ctrl+Alt+W 恢复，从托盘暂停和缩放，退出重启确认位置保存。升级用户如保留旧皮肤，可在托盘选择 Deepseek Chan。

四个展示姿势来自静态设定图；当前未制作行走、转身、唱歌骨骼或 Live2D 动画，不把静态姿势展示计为这些动画的实测。

## 2026-11-28 更新：Windows 11 原生编译与运行检查

上面的记录来自 Linux 交叉编译环境。加入主动表现、事件音效和渲染修复后的版本，已在 Windows 11 x64 上用 .NET Framework 4.8 的 `csc` 原生编译，并实际运行检查。

已在 Windows 实机确认：

- `tools/build_release.py` 与 `tools/test_release.py` 通过：四个 ZIP 的 CRC 与路径、Windows GUI 子系统的 PE、两套原生皮肤的二十张运行 PNG、四个姿势、BongoCat 固定视口与双手映射、源码包与参考图哈希。
- 程序可启动并持续运行，界面线程响应正常；240、320、400 三种输出尺寸下进程稳定，内存与句柄数在观察期间不增长，可从托盘正常退出。
- 渲染修复前后的 CPU 占用（空闲状态，8 秒内消耗的 CPU 时间，单核满载为 8000ms）：240px 5656ms → 156ms，320px 7875ms → 328ms，400px 7859ms → 484ms。修复前的数值与原始代码在实机上的表现一致。
- 八种合成音色的波形经独立脚本复算：时长与主频符合设计，首尾采样为零，无爆音。

尚未在 Windows 实机确认：

- **画面观感**未目视检查：倾斜、压扁、表情符号、打盹与醒来动画的实际效果，以及高缩放比例下整数像素步进是否顺滑，均需人工查看。
- **音效听感**未人工试听：音色是否悦耳、三档音量是否合适，需实际聆听。
- 键盘钩子跨应用跟随、鼠标穿透与 Ctrl+Alt+W 救回、多显示器与混合 DPI、开机自启等上文列出的项目，仍未逐项验证。
- `tests/CoreTests.cs` 的 276 条核心断言在本次更新后**未重新运行**（运行环境限制）。静态核对显示本次改动只新增成员，未修改或删除测试依赖的接口；应在可用的环境中重新运行一次。
