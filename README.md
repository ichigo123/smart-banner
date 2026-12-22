# 智能会标

在照片里定位红色 LED 字幕，预览新文字并保存图片。仓库同时提供网页版和 Windows 桌面版源码。

[在线使用](https://ichigo123.github.io/smart-banner/) · [纸间工具箱](https://ichigo123.github.io/smart-banner/toolbox.html) · [更新日志](CHANGELOG.md)

## 使用方法

使用近期的 Edge 或 Chrome。下载仓库 ZIP 并解压后，双击 index.html 也可以离线使用，无需安装网页依赖。

1. 打开或拖入照片。自动定位适合横向红字，如有偏差请在原图上沿整行拖框。
2. 输入文字，选择字体、灯色和底色，调整字号与辉光。网页版使用纯色覆盖选区，适合平整背景。
3. 查看原图比对后保存 PNG 或 JPG。请仅编辑获授权的素材，公开使用时标明修改，保留原始照片。

## Windows 桌面版

在装有 .NET Framework 4.8 开发包和 Windows SDK 的 Windows 10/11 上，用 Visual Studio 的 MSBuild 执行 `msbuild desktop/BannerEditor.csproj /p:Configuration=Release`。可用 /p:SdkVersion 指定已安装且包含 Windows.winmd 的 SDK 版本。运行 desktop/bin/Release/BannerEditor.exe。中文 OCR 需要系统中文识别包。

桌面版另有系统 OCR、候选字体比对、灯色与颗粒采样、通用标牌四角透视。网页和桌面程序各自独立。

## 隐私与许可

网页在本机处理输入，不主动上传材料。访问在线页面会向托管服务请求网页。请勿在公共网页处理涉密或受限材料，提交问题请用虚构数据。字体取自本机，仓库不提供字体文件。

作者 **爱吃狗**。个人项目，与任何单位无关。原创代码采用 [MIT](LICENSE)，组件说明见 [第三方声明](THIRD_PARTY.md)。

## 部署

GitHub Pages 选择 main 分支根目录。三个项目独立运行，工具箱按同一账号下的同级仓库名链接。离线使用全部工具时请将三个仓库分别放在名为 doc-typeset、photo-typeset、smart-banner 的同级目录。更换账号后同步修改本说明中的链接。
