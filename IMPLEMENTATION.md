# 鲸鱼娘桌宠实现接口

目标：Windows 10/11 原生透明悬浮宠物，离线便携 exe，.NET Framework 4.x（WinForms + System.Drawing），无额外运行时和管理员权限。

当前默认皮肤目录 `skins/deepseek-chan/`，用户参考图处理脚本 `tools/prepare_reference_skin.py`；旧版 `skins/whale-girl/` 保留。全尺寸透明 PNG 画布固定 640 x 640，图层接口不变。新版另有 `front/side/back/singing.png` 静态姿势供预览，`ARTWORK.txt` 记录来源。配置 `skin.json`：
```
{"id":"deepseek-chan","name":"Deepseek Chan · 小鲸","width":640,"height":640,"layers":{"body":"body.png","face":"face.png","blink":"blink.png","happy":"happy.png","keyboard":"keyboard.png","leftUp":"left-up.png","leftDown":"left-down.png","rightUp":"right-up.png","rightDown":"right-down.png","tail":"tail.png"}}
```
层级：tail → body → face/blink/happy（同一位置的可切换表情层）→ keyboard → leftUp/leftDown + rightUp/rightDown。所有 PNG 同坐标，对齐绘制。默认原始显示大小 320x320。表现可在透明画布内上下 3px 呼吸，眨眼，手臂 110ms 按下。按键分类：QWERTASDFGZXCVB12345 左；YUIOPHJKLNM67890右；Space双手/泡泡，Enter双手+开心/水花。不向 UI 传字串，不保存字符。

Windows 源码请放 `desktop/`，输出 .NET EXE 放 `dist/WhaleGirl/WhaleGirl.exe`（最终由主代理编译/复制素材打包），若 mono-mcs 可用则编译 `-target:winexe -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.Web.Extensions.dll`。

皮肤加载使用 JavaScriptSerializer，验证名字相对路径不得越界；默认皮肤从 EXE 旁 `skins/deepseek-chan/skin.json`；已保存的有效皮肤继续保留，失败时按新版、旧版依次回退。其他皮肤可放 EXE 旁 skins 下，托盘可切换，manifest 同上。

必需功能：1 单实例；2 每像素透明 UpdateLayeredWindow（避免透明键硬边），TopMost、工具窗口、不抢输入焦点；3 全局键盘低级钩子，回调只分左右动作通过轻量计数/状态传递，钩子异常不吞键，CallNextHookEx；4 可拖拽，记住位置，重启屏幕越界则归位；5 托盘菜单：暂停跟随、鼠标穿透、大小(240/320/400)、透明度(65/85/100)、置顶、特效、声音默认关闭、更换皮肤、重置位置、退出；6 注册 Ctrl+Alt+W 切换穿透/救回、Ctrl+Alt+P 暂停；7 设置保存 %LOCALAPPDATA%/WhaleGirl/settings.json，不保存按键文本；8 释放 hooks/hotkeys/bitmaps/GDI 句柄/单实例 mutex；9 首次运行短提示说明右键托盘+快捷键，不联网。

默认输出 pet 配色和外观由 PNG 决定；原生叠层动作与网页预览共用同套素材。请同时给 `desktop/build-windows.cmd` 用户本机通过 .NET Framework csc 编译用。测试时注意位数 IntPtr、GC delegate、MessageLoop hook、Form Load 前 Invoke、hook 安装失败可见提示，不将未实机测试说成已测试。
