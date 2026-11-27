# 鲸鱼娘键盘皮肤（kuroni/bongocat-osu Custom / mode 5）

此目录包含给 **kuroni/bongocat-osu mode 5 Custom** 使用的 PNG 皮肤，不是 ayangweb/BongoCat 的 Live2D 模型。当前形象读取自 `skins/deepseek-chan/`：由用户提供的设定图在本地抠图、拆分表情与手臂后制成。配置中的 `img/whale-girl/` 路径保留原名以兼容现有安装。

## 文件与复现

- `skin.zip`：可解压后复制到 BongoCat 程序目录的皮肤包。
- `skin-package/`：zip 内部结构的明文副本。
- `build_bongocat_skin.py`：可复现构建脚本，依赖 Pillow。

在项目根目录运行：

```sh
python -m pip install Pillow
python integrations/bongocat-osu/build_bongocat_skin.py
```

图片先按原图640×640合成，再等比缩放到352×352，居中放进kuroni程序的固定612×352窗口画布；不裁切图像。背景由尾巴、身体、键盘依次合成，脸和双手为可替换透明PNG。

## 键盘动作

- Face 默认 `face.png`；Enter（VK 13）触发 `happy.png`。
- 左手键区：QWERT / ASDFG / ZXCVB 与数字1–5；另含Enter和Space。
- 右手键区：YUIOP / HJKL / NM 与数字6–0；另含Enter和Space。
- 两个手部键区都把 Enter、Space 加入触发集合。因此常规情况下 Enter/Space 会同时压下左右手；Enter 另外令脸变开心。触发的是静态按压层，不是独立逐键动画。
- `blink.png` 保留在包内，但 mode 5 配置没有自动眨眼计时。

数字使用 upstream `src/input.cpp` 的 Windows 虚拟键码；该输入层明确映射字母、主键盘数字、数字小键盘、功能键、Enter、Space等键，并读取全局按键状态。不同 Linux/Wine 环境的按键行为不作保证。

## 安装

1. 安装/解压 upstream 的 Windows 版 `bongocat-osu`，找到 `bongo.exe` 所在目录。
2. 备份当前 `config.json`，避免丢失原有设置。
3. 解压 `skin.zip`，将其中的 `img/whale-girl/` 合并到程序目录的 `img/` 下。
4. 把本包 `config.json` 的 `custom` 对象合并到现有配置，并把顶层 `mode` 改为 `5`。本包 resolution 是 `612×352`，与 upstream 当前窗口一致；不要把它当成调节窗口的参数。保留自己其他顶层选项。
5. 启动程序；如果已启动，聚焦窗口后按 `Ctrl+R` 重新读取配置和图片。

## 兼容边界

- 只对固定版本/提交的 kuroni `bongocat-osu` mode 5 皮肤格式设计；不是可安装到 ayangweb/BongoCat 的模型包。ayangweb 的 Model3 需要真实 `.moc3` 模型，PNG 分层不能代替。
- kuroni 的 `include/header.hpp` 把窗口宽高编译期固定为612×352。builder 将原图等比缩放并留在窗口画布内，保证不会按640×640文件尺寸被意外裁切；角色因此会比全屏原稿小。
- 该 zip 是数据皮肤，不是独立桌宠或插件安装器；需要上游程序及其运行库。此会话没有 Windows GUI 实机加载验证。
- 本包配置按 mode 5、Windows 输入码和全局键盘读取制作；若你选择不同 runtime、修改了窗口构建参数或在 Wine/Linux 使用，需要自行测试。

## 来源与许可

- 上游 [`kuroni/bongocat-osu`](https://github.com/kuroni/bongocat-osu)，固定 commit [`0714582791529af714bc9a6a6a6f77497c7c561d`](https://github.com/kuroni/bongocat-osu/tree/0714582791529af714bc9a6a6a6f77497c7c561d)：mode 5 数据字段和图层循环见 [`src/custom.cpp`](https://github.com/kuroni/bongocat-osu/blob/0714582791529af714bc9a6a6a6f77497c7c561d/src/custom.cpp)，键码见 [`src/input.cpp`](https://github.com/kuroni/bongocat-osu/blob/0714582791529af714bc9a6a6a6f77497c7c561d/src/input.cpp)，固定窗口尺寸见 [`include/header.hpp`](https://github.com/kuroni/bongocat-osu/blob/0714582791529af714bc9a6a6a6f77497c7c561d/include/header.hpp)。项目 README/Windows兼容性说明见 [`README.md`](https://github.com/kuroni/bongocat-osu/blob/0714582791529af714bc9a6a6a6f77497c7c561d/README.md)。
- `UPSTREAM-MIT-LICENSE.txt` 保留 kuroni 软件许可原文；`skin-package/LICENSE.txt` 是本项目软件许可副本。`ARTWORK.txt` 记录用户参考插画来源及本地处理方式；参考图和角色 PNG 保留原权利，不因本项目 MIT 软件许可而改变。
- upstream 仓库已归档；兼容皮肤未来可用性取决于其旧 Windows 程序与依赖。
