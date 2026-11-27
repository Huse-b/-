# GitHub 调研与复用记录

调研日期：2026-11-27。下列上游软件记录沿用首版核对结果；新版形象来自用户直接提供的 Deepseek Chan 设定图，未重新联网调研上游。

## 新版参考插画

- 输入为本会话用户提供的 `scaled_4905.jpg` 规范化副本，1440×1080，SHA-256：`072dc90182c15f8bd56957aa0debc825b995b315a1d270a13413c18812a6871f`。项目内可复现副本为 `references/deepseek-chan-reference.jpg`。
- 图中可见署名 `@namemily2050`，作者身份未独立核实。原图和由其拆出的 PNG、头像图标及预览保留原权利，不作为项目原创插画重新许可。
- `tools/prepare_reference_skin.py` 在本地执行背景连通抠图、白边收紧和脚下印刷投影去除，提取正面、侧面、背面、唱歌四个姿势；只转移局部眼部或嘴部形成表情，并从原肩部锚定延展两臂构成敲击层。没有上传至图片服务，也没有调用生成模型。
- `skins/deepseek-chan/` 为新版默认皮肤。640×640 表示运行画布，原始人物来自设定图约 350×450 的区域；放大不增加原图细节。键盘为项目新绘制 SVG。四个展示姿势是静态资源，未宣称制作行走、唱歌或 Live2D 骨骼。
- 参考完整副本、未缩放表情部件、处理脚本、图层、`ARTWORK.txt` 和处理元数据保留在源码包中；运行包仅包含运行图层、展示 PNG 和来源说明。

## 软件与兼容接口

| 项目 | 许可证 | 找到的能力 | 在本项目中的运用 |
| --- | --- | --- | --- |
| [ayangweb/BongoCat](https://github.com/ayangweb/BongoCat) | [Apache-2.0](https://github.com/ayangweb/BongoCat/blob/master/LICENSE) | 桌面悬浮、全局输入反馈、自定义 Live2D 模型 | 参考“输入事件驱动左右手”与桌角陪伴交互。当前 Model3 资源引用 `.moc3`，因此本项目不把 PNG 皮肤标成可导入该运行时。 |
| [kuroni/bongocat-osu](https://github.com/kuroni/bongocat-osu) | MIT，以集成目录保存的上游原文为准 | Windows 键盘可视化、自定义 `mode=5`、PNG 图层及 `keyContainers` 映射 | 实际使用它的配置接口，生成鲸鱼娘背景、独立左右手和表情图层的兼容皮肤包，详见 `integrations/bongocat-osu/`。该上游已归档。 |

## 复用边界

BongoCat-osu 的配置与输入映射按固定版本 [`0714582791529af714bc9a6a6a6f77497c7c561d`](https://github.com/kuroni/bongocat-osu/tree/0714582791529af714bc9a6a6a6f77497c7c561d) 核对：[`src/custom.cpp`](https://github.com/kuroni/bongocat-osu/blob/0714582791529af714bc9a6a6a6f77497c7c561d/src/custom.cpp) 决定分层渲染和配置字段，[`src/input.cpp`](https://github.com/kuroni/bongocat-osu/blob/0714582791529af714bc9a6a6a6f77497c7c561d/src/input.cpp) 决定 Windows 键码支持，[`include/header.hpp`](https://github.com/kuroni/bongocat-osu/blob/0714582791529af714bc9a6a6a6f77497c7c561d/include/header.hpp) 定义固定 612×352 画布。兼容包把全部原生 640×640 图层统一缩放居中到该画布；配置中的 resolution 不会改变这个固定窗口尺寸。

- **直接复用的接口**：BongoCat-osu 自定义模式的配置结构与 Windows 虚拟键码映射。具体上游版本、源码定位、窗口缩放语义、导入步骤及兼容性检查，以集成目录的 README 和来源说明为准。
- **参考的交互设计**：全局键盘事件映射为角色左右手动作；空格同时按下，回车表情反馈；透明、置顶、拖动及后台陪伴。
- **本项目独立编写的部分**：Windows C# 便携宿主、单文件交互预览、素材构建与打包工具。未直接拷贝上述项目的桌面宿主源码，也未把上游桌宠可执行程序打进交付包。
- **旧版原创素材**：保留在 `skins/whale-girl/` 的蓝白鲸鱼帽、银白头发、鲸尾、小键盘、表情及双手 SVG / PNG；其绘图脚本仍保存完整路径定义。新默认皮肤使用前述用户参考插画，二者来源分别记录。

原生宿主选择 Win32 `WH_KEYBOARD_LL` + WinForms 消息循环接收动作，`UpdateLayeredWindow` 显示预乘 Alpha 图层，避免引入完整浏览器运行时。这个选择让交付包能够保持很小，并与现有 BongoCat 用户使用的 PNG 皮肤素材共用。

本程序为独立同人桌宠，不代表 DeepSeek 官方角色资产或官方产品。参考插画、商标与品牌权利归其各自权利人。
