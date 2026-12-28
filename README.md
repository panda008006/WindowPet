<p align="center">
  <img src="./assets/readme/hero.svg" width="100%" alt="WindowPet 1.5，Windows 桌宠与角色工作台">
</p>

<p align="center">
  <a href="https://github.com/panda008006/WindowPet/releases/download/v1.5.0/WindowPet-1.5.0-win-x64.zip"><strong>下载 WindowPet 1.5 · Windows x64</strong></a>
  &nbsp;·&nbsp;
  <a href="https://github.com/panda008006/WindowPet/releases/tag/v1.5.0">发布说明</a>
  &nbsp;·&nbsp;
  <a href="https://windowpet.cn/">官网</a>
  &nbsp;·&nbsp;
  <a href="https://windowpet.cn/#/gallery">角色广场</a>
  &nbsp;·&nbsp;
  <a href="./使用说明.md">使用说明</a>
</p>

**WindowPet** 是一款免费的 Windows 桌宠。选一只喜欢的角色放到桌面，单击互动，按住拖动，右键切换动作。也可以把自己的图片或短视频做成桌宠，导出 `.wpet` 发给朋友。

## 做一只自己的桌宠

打开工作台的「创造角色」。手里已有图片或视频，直接拖进「本地制作」。还缺素材，可以先选「单张图」「三动作 6×3」或「绿幕视频」，复制提示词到豆包，再把生成的素材拖回来。

<p align="center">
  <img src="./assets/readme/workshop-15.png" width="100%" alt="WindowPet 1.5 创造角色页面，包含豆包提示词、智能导入、拼装动作和公开分享">
</p>

- **智能导入**支持 PNG、JPG、WebP、GIF、MP4、WebM 和 `.wpet`。透明图片可以直接使用，绿幕素材可以预览抠图效果。
- **拼装动作**可以把待机、摸摸头、拎起来等动作分别放入一个角色，最多支持 9 个动作。也可以使用 [WindowPet-Skill](https://github.com/panda008006/WindowPet-Skill) 制作角色包。
- **公开分享**可上传不超过 12 MiB 的角色包，无需附演示视频。通过检查后作品可公开下载。只分享原创或已获授权的素材，保留回执，便于日后撤回。

<p align="center">
  <img src="./assets/readme/workshop-actions.png" width="100%" alt="在拼装动作中预览小西的三组动作">
</p>

图中为 1.5 发行包内的工作台页面，使用示例数据在浏览器中预览。

## 下载与更新

适用于 64 位 Windows 10 / 11，需要 .NET Framework 4.8 和 Microsoft Edge WebView2 运行时。

1. 下载 [`WindowPet-1.5.0-win-x64.zip`](https://github.com/panda008006/WindowPet/releases/download/v1.5.0/WindowPet-1.5.0-win-x64.zip)（约 194.6 MiB）和 [SHA-256 校验文件](https://github.com/panda008006/WindowPet/releases/download/v1.5.0/WindowPet-1.5.0-win-x64.zip.sha256)。程序未签名，请核对来源和摘要。
2. 完整解压到较短且可写的新目录，保留 `versions` 文件夹，双击最外层的 `WindowPet.exe`。
3. 再次打开程序进入工作台。关闭工作台后桌宠会继续运行，从托盘菜单可以退出。

```powershell
Get-FileHash .\WindowPet-1.5.0-win-x64.zip -Algorithm SHA256
```

预期 SHA-256 为 `4bec1938a927a3e84ae8d112870229a2d82981586778ad90af124a5453d5bae3`。

**从旧版升级**时先退出程序，备份旧目录和 `%LOCALAPPDATA%\WindowPet\v0.1`。在线更新会保留旧启动器。要使用新版启动回退功能，请完整解压新包。回退只切换程序版本，旧版可能无法显示部分新角色。详见[更新与备份](./使用说明.md#更新与备份)。

<p align="center">
  <img src="./assets/readme/workflow.svg" width="100%" alt="解压启动、导入和导出角色包、用豆包制作素材">
</p>

## 源码与许可

本仓库提供 C# 桌面源码、工作台页面和测试，桌面源码以 [MIT](./LICENSE) 许可发布。角色素材及第三方组件各有使用条件，见[素材署名](./素材署名.md)、[NOTICE](./NOTICE) 和 [WebView2 许可](./vendor/WebView2-LICENSE.txt)。

公开源码不含发行版构建所需的全部角色原图、预编译资源和 WebView2 二进制依赖。直接使用请下载上方 Windows 便携包。
