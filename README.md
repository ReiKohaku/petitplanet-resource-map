# 星布谷地资源地图 · v1.1.1

[![Release](https://img.shields.io/badge/Release-v1.1.1-blue?style=flat-square)](https://github.com/WeskNissenFOX/petitplanet-resource-map/releases/tag/v1.1.1)
[![Downloads](https://img.shields.io/github/downloads/WeskNissenFOX/petitplanet-resource-map/total?style=flat-square&label=Downloads&color=blue)](https://github.com/WeskNissenFOX/petitplanet-resource-map/releases)
[![Stars](https://img.shields.io/github/stars/WeskNissenFOX/petitplanet-resource-map?style=flat-square&label=Stars&color=blue)](https://github.com/WeskNissenFOX/petitplanet-resource-map/stargazers)
[![Forks](https://img.shields.io/github/forks/WeskNissenFOX/petitplanet-resource-map?style=flat-square&label=Forks)](https://github.com/WeskNissenFOX/petitplanet-resource-map/forks)
[![Issues](https://img.shields.io/github/issues/WeskNissenFOX/petitplanet-resource-map?style=flat-square&label=Issues)](https://github.com/WeskNissenFOX/petitplanet-resource-map/issues)
[![Last commit](https://img.shields.io/github/last-commit/WeskNissenFOX/petitplanet-resource-map/main?style=flat-square&label=Last%20commit)](https://github.com/WeskNissenFOX/petitplanet-resource-map/commits/main)
[![License](https://img.shields.io/badge/License-PolyForm_Noncommercial_1.0.0-blue?style=flat-square)](https://github.com/WeskNissenFOX/petitplanet-resource-map/blob/main/LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D4?style=flat-square&logo=windows&logoColor=white)](https://github.com/WeskNissenFOX/petitplanet-resource-map/releases/latest)

一个本地运行的星布谷地资源地图：通过 Windows PSS 外部快照读取当前游戏世界，在浏览器里查看地形、3D 模型、植被、矿石、建筑、家具、玩家和其他实体。**不注入 DLL、不写游戏内存、不修改游戏文件。**

本项目为独立工具，与游戏官方无关联。免费、开源，禁止任何形式的付费售卖或商业分发。

## 重要风险提示

本工具通过 Windows PSS 创建游戏进程的内存快照，并读取、解析其中的游戏内部数据，非纯视觉识别或模拟输入工具。

虽然本工具不注入 DLL、不主动写入游戏内存、不修改游戏文件，但仍可能违反游戏用户协议或触发反作弊机制，存在账号封禁风险。目前无法保证使用安全性。

## 下载

- [GitHub Release](https://github.com/WeskNissenFOX/petitplanet-resource-map/releases/tag/v1.1.1) 附件：`PetitPlanet-Resource-Map-v1.1.1-windows-x64.zip`
- 蓝奏云备用：https://wwapd.lanzn.com/ir3Qx4kjpbbg 密码：`6quz`
- 蓝奏云文件应与 GitHub Release 附件一致；如不一致，请使用 GitHub Release。
- SHA256：`5b99c50d6c0082800cbafda9ef8d1fa9940a3392c454cd6875503ff56a5af11c`
- 完整包大小约 48.5 MB。

> **本次为作者手动授权的 v1.1.1 完整包**：保留 EXE、Python 运行时、HTML/控件布局、启动器和完整模型；不适用 v1.1.0 起“仅源码/接口”的发布方式。
>
> **本包不提供任何游戏原生图标，也不提供降低画质的游戏原生图标。** 推荐优先从当前游戏资源自行提取图标；v1.0.6.3 的图标仅作临时备用，旧版复制可能存在缺图标、错图标或映射过时的问题。未补齐时，部分图标会回退为矢量图形或空图标。

### 图标获取

优先从当前游戏资源自行提取 `UISprite/Load/Item` 图标，并生成与当前版本匹配的 `icons/manifest.json`。v1.0.6.3 的图标只建议作为临时备用。

```text
PetitPlanet-Resource-Map-v1.0.6.3-windows-x64.zip
└─ icons/
   ├─ *.png                 （3932 个 PNG 图标）
   └─ manifest.json
```

仅在暂时无法自行提取时，才把 `icons/` 整个目录复制到本包根目录（与 `PetitPlanetMap.exe` 同级），然后重新启动或刷新页面。**这是临时备用方案，不推荐长期使用。**

注意：旧版图标可能缺少当前版本新增的物品/生物，文件名、映射或质量可能过时，复制后可能出现缺图标或错图标；出现问题时请以自行从当前游戏资源提取的结果为准，不要长期依赖旧版图标。

## 快速开始

1. 解压 `PetitPlanet-Resource-Map-v1.1.1-windows-x64.zip`。
2. 需要图标时，优先从当前游戏资源提取；v1.0.6.3 的 `icons/` 仅作临时备用。
3. 运行 `PetitPlanetMap.exe`。
4. 按启动器提示确认风险并启动服务。
5. 在页面点击“单次抓取”，识别当前游戏账号并重建星球地形。

首次抓取只读取当前账号的星球数据；地形、实体和账号进度在本地重建。

## v1.1.1 更新摘要

- 渲染器大幅重做
- 地形地图 GPU 渲染化
- 新增对 29 种路面的渲染支持
- 性能与缓存进一步优化
- 地图视角与透视重做

完整更新说明见 [Release v1.1.1](https://github.com/WeskNissenFOX/petitplanet-resource-map/releases/tag/v1.1.1)。

## 功能概览

- 3D 模型与 WebGL 地形渲染，支持全岛自由透视视角
- 独立平面视角
- 29 种路面材质、边缘连接和地砖接缝处理
- 作物/土坑深色土壤材质
- 生物、资源、建筑、家具、玩家和 NPC 图标/模型显示
- 品质、星级、图鉴、炫彩和描边筛选，以及图标大小调整
- 昼夜主题切换
- 单次抓取、持续抓取、抓取状态和诊断工具
- 塔法营地按中心广场模型渲染，且不可选中
- 本地缓存和资源占用优化

## 已知问题

- 部分平湖/河格在特殊高差处仍可能显示竖直水面；相关水面修复已回退，后续版本继续处理。
- 未放置 `icons/` 时，部分原生图标不可用，将回退到矢量图形或空图标。
- 游戏更新后部分字段、资源名或图标映射可能失效，需要重新适配。
- 本工具不保证所有游戏版本都可用，请先查看风险提示。

## 授权与素材

- 代码采用 **PolyForm Noncommercial 1.0.0**，详见 [LICENSE](LICENSE)。
- 免费、开源，禁止任何形式的付费售卖或商业分发。
- 本次完整包包含 269 个模型：257 个参考站派生模型**全部经过修改**（配色、球体细分、圆柱/圆锥段数等），另有 12 个项目自制模型；不包含 `models-3d-reference.json`。
- 游戏图标、地形、地图布局和实体数据归游戏及其权利人所有，不在代码许可证范围内；本包不提供游戏图标。
- 详细来源与第三方说明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 历史开发说明

旧 v1.0.3 时期的开发笔记与实验记录已归档到 [docs/README_legacy_v1.0.3.md](docs/README_legacy_v1.0.3.md)，不再作为当前版本的主要说明。

## 服务地址设置

启动器中点击"工具箱·设置 → 服务设置"，或在主界面服务卡片点击"修改"，即可编辑本地服务的监听地址和端口（默认 `127.0.0.1:8791`）。设置保存在 `state/server_settings.json`，软件更新时不会被清除；若服务正在运行，保存后会自动重启以应用新设置。需要局域网访问时可绑定 `0.0.0.0`，此时同一网络的其他设备可通过 `http://<本机IP>:<端口>/` 访问地图页面。

## 本地服务安全

- 服务默认监听 `127.0.0.1`，可在启动器中修改；绑定回环地址时每次请求校验 `Host`，只接受本机地址，拒绝 DNS Rebinding 形式的域名 Host。绑定 `0.0.0.0` 时会放宽 Host/Origin 以允许局域网访问，写操作仍要求自定义请求头。
- 所有写操作要求同源 `Origin`（或浏览器 `Sec-Fetch-Site: same-origin`）和自定义请求头 `X-PetitPlanet-Action`，浏览器跨站页面无法直接触发抓取或停止。
- 响应带 `X-Frame-Options: DENY`、`Content-Security-Policy: frame-ancestors 'none'` 等头部，防止被其他页面嵌入点击劫持。

## 免责声明

本工具由第三方（非官方）制作，使用 Windows 系统级服务 PSS 快照读取克隆进程数据，可能违反游戏用户协议或触发反作弊机制，无法完全保证安全性和游戏账号权益。若继续使用，视作你已理解并自行承担相关风险。

若使用本工具获取实际利益，视作违反项目开源协议中的“禁止任何盈利及商用行为”，属于个人行为，由使用者自行承担一切责任与后果。
