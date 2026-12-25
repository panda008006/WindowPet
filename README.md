<p align="center">
  <img src="./assets/readme/hero.svg" width="100%" alt="WindowPet v0.1.2 — 干净轻量的 Windows 桌面透明伴侣与角色工作台，支持 .wpet 一键导出与双击拖入直装">
</p>

<p align="center">
  <a href="https://github.com/panda008006/WindowPet/releases/download/v0.1.2/WindowPet-0.1.2-win-x64.zip"><strong>下载 Windows v0.1.2 便携包</strong></a>
  &nbsp;·&nbsp;
  <a href="https://github.com/panda008006/WindowPet/releases/tag/v0.1.2">Release 说明</a>
  &nbsp;·&nbsp;
  <a href="https://windowpet.cn/">官方网站</a>
  &nbsp;·&nbsp;
  <a href="https://github.com/panda008006/WindowPet-Skill">AI 自制桌宠技能 (WindowPet-Skill)</a>
</p>

**WindowPet** 是一款干净轻量的 Windows 桌面透明伴侣与角色工作台（C# .NET Framework 4.8 + WebView2）。桌面只留纯净透明桌宠与右键动态菜单，工作台支持分类换装、`.wpet` 一键导出分享、双击/拖入免审核直装，以及配合开源 **[WindowPet-Skill](https://github.com/panda008006/WindowPet-Skill)** 用 AI 自建专属桌宠。

## 界面实拍

<p align="center">
  <img src="./assets/readme/showcase-studio.png" width="100%" alt="WindowPet v0.1.2 极简分类工作台：角色广场分类切换、左下陪伴控制栏与偏好设置">
</p>

<p align="center">
  <img src="./assets/readme/showcase-export.png" width="100%" alt="WindowPet v0.1.2 .wpet 一键导出与分享：卡片右上角导出 .wpet，支持双击或拖入桌宠本体免审核直装">
</p>

<p align="center">
  <img src="./assets/readme/showcase-create.png" width="100%" alt="WindowPet v0.1.2 创造角色与 AI 自建：一键复制 WindowPet-Skill 指令，支持拖入透明图片或 .wpet 文件">
</p>

## 下载、安装与校验（v0.1.2）

1. 前往 **[WindowPet v0.1.2 Release](https://github.com/panda008006/WindowPet/releases/tag/v0.1.2)** 或直接下载 [`WindowPet-0.1.2-win-x64.zip`](https://github.com/panda008006/WindowPet/releases/download/v0.1.2/WindowPet-0.1.2-win-x64.zip)（约 `194.6 MiB`，免安装便携版）。
2. 解压到任意可写目录后，双击 `WindowPet.exe` 启动；右键桌宠可切换动作、打开工作台、找回主屏或隐藏到托盘。
3. **SHA-256 完整性校验**（PowerShell）：

```powershell
Get-FileHash .\WindowPet-0.1.2-win-x64.zip -Algorithm SHA256
# 预期值：D8A73AAB4C7B2E226F54A34A565CF77AF7FF977ABD28E98CC1535E8646A075AA
```

- **系统要求**：Windows 10 / 11 64 位、系统自带 `.NET Framework 4.8` 与 `Microsoft Edge WebView2` 运行时。
- **未签名提示**：当前开源免费版未购买商业代码签名证书，首次运行如遇 Windows SmartScreen 拦截，可先核对上方 SHA-256，再点击「更多信息 → 仍要运行」。
- **本机数据隔离**：个人设置、缓存与导入角色保存在 `%LOCALAPPDATA%\WindowPet\v0.1`，升级版本时自动保留。

## `.wpet` 分享与 AI 自建工作流

<p align="center">
  <img src="./assets/readme/workflow.svg" width="100%" alt="WindowPet 三步工作流：下载解压启动、导出与拖入 .wpet 免审核直装、用 WindowPet-Skill AI 自建专属桌宠">
</p>

- **一键导出与直装**：在工作台「我的桌宠」点击卡片右上角导出按钮即可生成 `.wpet` 文件；收到朋友的 `.wpet` 时，直接**拖到桌宠本体**或**双击 `.wpet`** 即可免审核导入。
- **用任意 AI 做自己的桌宠**：打开 **[WindowPet-Skill](https://github.com/panda008006/WindowPet-Skill)**（或在工作台「创造角色」页一键复制指令），把宠物照片、短视频或 `6×3` 精灵表发给任意 AI，默认仅需 `Pillow + NumPy` 即可生成零残影、零绿边的 `.wpet` v2 角色包。

## 开源协议与素材版权说明

- **源码协议**：本仓库中的 WindowPet 桌面端源码按 **[MIT License](./LICENSE)** 开源；第三方组件致谢（如 Microsoft Edge WebView2 SDK）见 [`NOTICE`](./NOTICE) 与 [`vendor/WebView2-LICENSE.txt`](./vendor/WebView2-LICENSE.txt)。
- **素材边界**：为保持开源源码树纯净、规避第三方 IP 或非 MIT 协议冲突，大型预编译角色帧缓存、高清 `.wpet` 发行包、原始绿幕母带以及社区/同人角色素材均不纳入本代码仓库，由 [GitHub Releases](https://github.com/panda008006/WindowPet/releases) 与 [windowpet.cn](https://windowpet.cn/) 按各自素材许可独立分发。用户本机自行导入的图片与 `.wpet` 仅留存本地。
