# PetitPlanet 实时读取与 3D 地图（2026-12-15）

## 下载与更新（当前 v1.0.3）

- GitHub Release：https://github.com/WeskNissenFOX/petitplanet-resource-map/releases/tag/v1.0.3
- 蓝奏云备用：https://wwapd.lanzn.com/iwZeo4k7cz4d 密码：hgbq
- 更新说明：见仓库 `RELEASE_NOTES.md`
- 更新检查优先走 Cloudflare 通知；Cloudflare 只提供 `update.json`，不代理 ZIP。
- 下载入口保持 GitHub Release 与蓝奏云。


目标：替代原 Codex 会话的 `PSS_CAPTURE_VA_CLONE` 每 2 秒一次、导致游戏卡顿的采集方式，
建立低延迟、可连续读取的实时数据通道，并用实时地图取代“手动点一次”的平面图。
原产物在
`C:\Users\Administrator\Documents\Codex\2026-12-15\itplanet-exe-8\outputs\PetitPlanet-audit`。

## 当前状态（已验证）

- **卡顿根因**：旧 `record_operations.py` 每 2 秒 `PssCaptureSnapshot(PSS_CAPTURE_VA_CLONE)`，
  克隆数 GiB 地址空间；单次 API 0.3–1.6 s，并叠加堆扫描压力。
- **新通道**：`SetWindowsHookEx(WH_GETMESSAGE)` 把 `bridge/ppbridge.dll` 载入
  `PetitPlanet.exe` 主线程；DLL worker 线程用 `ReadProcessMemory(GetCurrentProcess())`
  在游戏进程内批量读取；控制器通过 `Local\PetitPlanetBridge` 共享内存 + 命名事件收发请求。
  不需要 `PROCESS_VM_READ` 句柄、不需要克隆、不写游戏内存、不挂起进程。
- **实测**：受 HoYoProtect 保护的游戏进程可注入、可读；单次读取延迟约 0.01 ms。
  实时采集（约 20 Hz 目标）每帧 5–10 ms，其中批量读取 3–5 ms；当前世界约 2,400 个
  活动实体（数量随地图变化）、约 414 个带 proto 状态，包含花、树、灌木、草丛、作物、鱼、
  虫、贝壳、家具、建筑、玩家和 NPC 等。
- **详细地形（实时 TGrid 绝对高度）**：当前游戏 `TGridCtrl` 的 `832×416` 地形类型格和
  `833×417` **顶点高度层**（每节点 2 字节：绝对高度级 0–8 + 标志字节，TGrid 字段
  `<symbol:0xe6f77fe360cd5481>`，原地址 256 字节处）已读出并存到 `state/terrain-live/`。
  高度层 0–8 级，实测约 **0.6 米/级**（玩家世界 Y=0.611 时所在节点高度级为 1；旧图 8 级≈4.8 米，
  与旧验证记录一致）。每格取四角最高级作为**平顶台阶**：高台内部整块抬高、台阶侧壁即高差，
  不再画紫色悬崖边框，也不做坡面。陆地颜色以 **2 层的浅绿 `#b7d8a1`** 为基准：2/4/6/8 层用基准色，
  1/3/5/7/9 层用暗一档的绿色 `#9bc985` 交替（与用户示例“2 层=10，1/3 层=5，4 层=10”一致）。
  海洋/河流/海滩/滩涂全部填色，**地图没有白色空格**。旧 `HeightMapNodeData` 32 位数组仍保留
  作原始记录，但地形渲染使用的是上述顶点高度层。
- **地形侧壁背面剔除**：每格侧壁只在邻居更低**且该侧面朝向镜头**时绘制；判定与方块模型共用
  相机空间公式。之前四面都画，高台背向镜头的内侧面会从正面露出来，形成“透过悬崖看到另一个
  面”的矩形窗口；现在只画朝向镜头的 1–2 个面，旋转到任意角度都不会再出现内部面。
- **地形高度配色**：陆地顶面恢复按绝对高度分层：1 层 `#A7CF6A`、2 层 `#97C851`、3 层 `#5FB734`，之后逐层加深（`#4EA92A`、`#409A22`、`#358C1C`、`#2B7D17`、`#236F12`、`#1C620E`）；侧壁顶部草皮带也跟随该层颜色。
- **地面材质（已知限制）**：目前这版**不画路面**。TGrid `overlay` 虽然能读出高/低字节掩码和连通形状，但我们没有找到可靠、可验证的“掩码→路面材质”规则；之前反复猜测石砖/草地覆盖效果都不对，所以已撤掉全部石砖贴图、铺路层和圆角包边。陆地现在统一为草地，作物格为深土，河流/海洋/海滩/滩涂保留各自颜色。图例也去掉了“石砖路面”。
- **实时地图 UI 与 3D 模型**：地形底图逐格绘制（2D canvas）；树、灌木、花、建筑、家具（含墙、栏杆、灯具、容器、坡道）用 WebGL（Three.js）渲染真正的 3D 模型，随视角旋转/俯仰呈现真实几何；矿体、礁石、玩法设施、NPC/玩家仍用简化方块，鱼/虫/贝壳/珊瑚/物品/船只等用游戏原生 UISprite 图标（保持原始宽高比，无原生图标时回退类别 SVG）。2D `#entities` canvas 负责这些方块、图标和拖动；WebGL `#models3d` 在同一套投影下渲染 3D 模型，两层通过同一个 `projXZ` 相机对齐；点击实体显示完整字段。TGrid `overlay` 低字节层是**石砖路面**，高字节 `0x80xx` 默认是草地；作物格单独用深土色。80046 是广场用地、80047 是友邻中心、20070 是星球树、80005 是码头，分别有独立模型；1450、2601 也换成自制模型。
- **实体朝向**：采集器从 Transform (+0xEC) 读取四元数，浏览器换算成水平偏航角后作用于 WebGL 实例；墙体/栏杆/商店等不再全部朝北，墙段在 (348.5,187) 可以首尾相接。命中蒙版的朝向索引也叠加实体偏航角。自定义模型用 `yawOffset` 修正与游戏本地模型的 180° 差异（友邻中心、码头均经过校准）。
- **真实 3D 渲染**：新增 `#models3d` WebGL 层，Three.js 使用自定义投影矩阵，与地图的 `projXZ` 完全一致（数值验证到 1e-13 像素）。每个模型的全部 part 合并为一个 BufferGeometry，再按模型 key 用 `InstancedMesh` 合批（当前约 100 个批次、约 2,200 个实体实例）；模型随相机旋转改变朝向，不再切换 8 方向贴图。树/灌木/花/建筑/家具等 145 个模型来自第三方数据的二次改色/改高度版本；18 科农作物另有 73 个自制模型；另外补了 6 个参考站没有的自定义模型（友邻中心、友邻中心广场、星球树、码头、络米购物机、魔发星河画框）。3D 层位于地形与 2D 标记之间，图钉/标签/玩家标记仍覆盖在最上层。
- **渲染与性能**：实体层由 SVG 改为独立的 2D canvas + WebGL canvas，只保留少量 SVG 标签/指北针；2D 图标/方块和 WebGL 3D 使用同一相机。地图数据键未变化时不重建 2D 实体，3D 实例矩阵只在数据/相机变化时重写；拖动时仍**不隐藏任何实体**（3D 与 2D 都不隐藏），滚动/旋转用 `requestAnimationFrame` 合并重绘。鱼/虫/海滩生物等游走实体每秒更新位置，其余即时重绘。当前约 2,250 个实体下页面约 18–19 fps，2D 命中约 2,030 个。
- **图标提取**：`scan_sprites.py` 用 AnimeStudio CLI 扫描游戏 2,029 个 HYG 块，`extract_icons.py`
  从 42 个含图标的块导出 `UISprite/Load/Item` 下 7,648 张原始 PNG（3,933 个不重复图标 stem；
  去重后 7,732 个文件，加上 42014 补充图标共 7,733 个 PNG），写入 `icons/` 与
  `icons/manifest.json`。物品图标清单 4,973 行中 4,952 行成功映射；剩余 21 行
  （20012、39001–39006、60576–60583 等）在当前游戏中已没有对应的 UISprite 资源。
  猫爪蛤（42014）没有原生 UISprite 图标，`icons/42014_maozhuage.png` 使用用户示例中的贝壳图标补充；
  42015/42016 映射原生贝壳图标 `30050_Item_299Qita_beike_b.png`，42017/42018 映射原生珊瑚枝图标
  `30051_Item_299Qita_shanhuzhi_b.png`（`extract_icons.py` 的 custom 表可复现）。所有页面图标
  都用 contain 或按原始宽高比绘制，不压缩成长宽一致的方块。
- **悬停气泡**：普通物品/鱼/虫/贝壳等显示渐层图钉形气泡，气泡内是对应物品的原生图标（保持比例），
  右侧深色名称牌显示中文名；树/矿/作物/花/菌等有采集次数的资源显示小卡片（仍带具体图标 +
  剩余耐采次数）；玩家悬停卡片显示昵称和 UID。命中检测不再用矩形包围盒：3D 模型和图标都按当前朝向的 alpha 命中蒙版判断，
  所以光标从树冠/图标边缘移到包围盒内的空白处时气泡也会立刻消失；蒙版只用于命中（透明 PNG，
  不参与画面绘制；模型本身由 WebGL 显示）；外加 `pointermove` 全局监听、`pointerleave`/
  `mouseleave`/blur 和 250ms 看门狗兜底。鼠标离开实体、离开地图、切到工具栏/侧栏或拖动开始时气泡都会隐藏；数据更新时
  会重新校验命中，光标仍压在实体上则保留、已经离开则隐藏。
  另外修复了一个隐藏失效的根因：`.tip.card`/`.tip.pin` 的 `display:flex` 写在 `.tip.hidden`
  之后，同优先级覆盖了 `display:none`，导致元素虽然带着 `hidden` 类却仍然可见；现在
  `.tip.hidden` 使用 `display:none !important`，并用 `getComputedStyle(...).display` 验证，
  不再只看 class。
- **玩家昵称**：本地玩家昵称从 `PlayerSyncData.nickname_`（`+0x50`，C# string）读取并每秒刷新；
  其他玩家入场后如果不在 discovery 的静态 sync 列表里，采集器会在检测到未知 `Avatar/GoodAvatar`
  实体时按 GUID 扫描 `PlayerSyncData`，补入 UID 与昵称并加入玩家目录。地图标签优先显示昵称，
  UID 在悬停卡片与详情中显示；暂时解析不到时回退“UID xxx”或“玩家”，不再显示 19 位原始 GUID。
- **3D 模型来源与二次改绘**：树（26 个含树苗）、灌木（2 个）、花（49 个）、建筑（12 个）、
  设施（3 个）、桥（8 个）、坡道（9 个）以及当前地图使用的家具/装饰/灯具/容器等 145 个模型，
  来自第三方公开模型的几何/部件数据，但已经重新配色、调整高度、合并成运行时 3D 几何；不是
  原样搬运，也没有打包第三方的原始模型、字体或 UI 图片。树/花高度按游戏格高重标定；家具类
  不再为了 2D 图标可读性放大（避免出现比树还高的摊位）。第三方模型库没有农作物模型，18 科作物
  （年轻/成株/奇异/丰硕 + 土坑，共 73 个）是本项目自制的低多边形 3D 模型。
- **模型覆盖**：当前地图实测（2026-12-16）树木 138/138、灌木 36/36、花 1,394/1,394、
  农作物 97/97、家具 130/130、建筑 12/12 全部进入 3D 渲染（`models3D.meshes` 约 100 个批次）；
  矿体、礁石、玩法设施、NPC/玩家仍是方块模型；鱼/虫/贝壳/
  珊瑚/物品等仍是原生图标。建筑数量从 19 降到 12 是因为世界原点上的 7 个 prefab 幽灵建筑
  （3×80065 格连商店 + 4×友邻中心模板）被过滤，不是丢失真实建筑。
  NPC/玩家方块显示在 3D 之上，图钉/标签在最上层。
- **旧方块说明**：矿体 = 石基 + 矿块（铁矿石深灰岩 + 锈色矿块，石英浅灰岩 + 浅色晶柱，铜/金/石矿
  各有配色）；礁石 = 多块岩石；玩法设施 = 台面 + 四柱 + 青色顶棚；NPC/其他玩家/本地玩家 =
  两块极简方块人（本地红色、其他玩家蓝色、NPC 橙色）。这些 2D 面按相机视角做背面剔除和深度
  排序，悬停/选中分别有绿色/红色外框。
- **农作物中文名补齐与特殊变异株**：全部 18 个 `11_Crop` 家族都能从资源名还原为中文植株名
  （水稻、甜瓜、黄瓜、卷心菜、辣椒、小麦、番茄、玉米、土豆、菠萝、胡萝卜、茄子、大蒜、草莓、
  火龙果、蓝莓、百香果等 + “植株”）。特殊作物植株按资源前缀区分并写进名字：
  `shouruo`=瘦弱、`yiban`=一般、`yixing`=**奇异**、`juxing`=**丰硕**、`teji`=奇特；例如
  “奇异水稻植株”“丰硕小麦植株”“奇异辣椒植株”，不再全部叫基础名。模型上：18 科均有年轻/成株两档低多边形 3D 模型，奇异株为偏色叶丛 + 双果，丰硕株为更大/更多果实，
  普通株保持基础色；另有 `tukeng` 土坑模型。作物模型是本项目自制的，不来自第三方模型来源。
- **实体中文名：正式配置名 + 拼音兜底**：从游戏原生图标资源清单接入 **581 条“配置中文名”**
  （562 个资源 stem），并写入 `terrain.json` 的 `official_names_by_config` /
  `official_names_by_stem`，页面优先使用；例如 `44061` 蚕蛾（不再是旧映射“蔗”）、
  `43052` 红石蟹、`44123` 小丑鼠妇、`50295` 李树、`50198` 白色雏菊。其余实体按资源名做
  颜色+品种+株/花苞（花卉）、品种+作物（作物产物）、树苗/家具/设施词表等拼音兜底；
  `build_ui_data.py` 读取清单并刷新名称表。仍在游戏数据中没有正式中文名的少量纯装饰家具/
  场景（清单标为“待核对正式中文名”）保留类别名，不强行杜撰。
- **容器内生物不单独画在地图上**：大型生态昆虫缸/鱼缸等容器家具（资源名含
  `shengtai…gang` 或 `yugang`）里的鱼、昆虫、海滩生物仍是世界里的 active 实体
  （它们的 `parent_guid` 是 0，不能靠父子关系判断），页面按“距离容器 ≤1 格”匹配到最近的
  容器（当前地图 8 个容器、7 只对应生物：银目天蚕蛾、2 只小丑鱼、罗非鱼、正直爱洁蟹、
  染雪毒蛾、蚕蛾），不把它们当自由实体单独绘制；容器本身保留，悬停卡片和详情面板都会显示
  “内含 名称、名称”，图例计数也不含这些容器内生物。别的自由鱼/虫不受影响。生态缸家具本身补了中文名
  （小型/中型/大型生态昆虫缸、生态鱼缸、生态赶海缸）。
- **礁石按大礁石聚合**：当前地图 27 个礁石实体按 **5 格内两两相邻**（complete-linkage，禁止
  沿海岸链式扩展）归为 **19 块**：1 块三洞、6 块两洞、12 块单洞。每块画一个 3D 礁石模型；
  **不再渲染独立的礁石洞图标/标记**，洞数写在“大礁石X · N洞”标签和详情里，岩面只画小暗点；
  悬停/点击显示所属大礁石，并注明“洞里概率刷新龙虾”。礁石实体没有官方分组字段
  （parent_guid=0、tag 只有“礁石”），阈值在 `live_view_2p5d.js` 的 `REEF_LINK_DISTANCE`
  （5 格，约 3 米）。
- **纯装饰隐藏**：`海底珊瑚`（`13_Seaplants/*haidishanhu*`，当前 75 个）和 `浮水植物`
  （`5_DuckWeed`，当前 8 个）不参与任何玩法，默认从地图和图例中隐藏；`8_Shell` 下可采集的
  `鹿角珊瑚` 不受影响。
- **其他玩家**：`Avatar/GoodAvatar` 中除本地玩家外的实体使用蓝色方块小人模型，标签优先显示
  游戏昵称（无昵称时回退 UID），图例仍单独统计人数；`Avatar/NPC2` 作为 NPC 模型显示。
  当前地图可同时显示多名其他玩家。
- **船只/玩法设施名称**：`GameplayEntity/8_StarSea/Car/Car_Dock` 是码头/船只辅助实体，现已不显示
  （不再当船只图标）；
  不再因 `config_id=0` 被旧映射误标成“梨树”；config 0 不再参与名称映射（`build_ui_data.py`
  也已过滤），其它 config 0 实体按资源名显示。`10702 …_liwutai` 和 `10703 …_jianmianlijia`
  是码头的季节性礼物设施，当前按码头辅助实体一起隐藏（游戏码头截图里没有它们）。
- **河流与瀑布**：河流格水面比所在高度级低 0.25 级（约 0.5 视觉格，河岸保持原高度），
  水面上的鱼影等图标也按降低后的高度放置。**只有河流格流向更低的河流格且落差至少 2 个
  高度级（约 1.2 米）** 才画亮蓝色瀑布和白色水花；1 层台阶只做普通阴影侧壁，
  河→陆/河岸也不画瀑布。当前地图 120 条河→河落差边中，115 条为 1 层、仅 5 条为
  2 层（`x=382, y=224..228` 的竖向河段）才画瀑布；另有 10 条河→陆边已排除。
  当前地图有 1914 个河流格。
- **透视视图**：不使用正交投影。相机位于目标上方固定距离 `cam.dist`（随岛屿对角线
  **2.0 倍**、最小 340 格），俯仰角 28–82°；按真实透视做近大远小和透视除法，图标和
  SVG 标签尺寸都按 `dist/depth` 缩放。此前 1.35 倍距离的梯形畸变较强，已调轻。
  全岛取景按当前地形实际格子的投影包围盒拟合；旋转/缩放/平移保持不变。
- **实时性验证**：玩家从 `(4.80, 6.90)` 走到 `(4.72, 8.66)` 时，采集器逐帧读到坐标变化并
  输出 `MOVE`；活动实体从 525 变 543 也被捕获。
- **地图切换后的旧素材缓存**：`asset_cache` 以 Unity 资产指针对 key；切换地图后指针可能被复用，
  旧映射会把新地图的实体显示成旧地图的素材（实测：某处新地图实际是海底珊瑚，页面曾显示旧的
  “白朱顶红株”）。现在 `rebind_world()` 会同时清空 `meta`、`proto`、`asset_cache` 等 per-map
  缓存；另外每 2 秒全量校验时，若出现大量新活跃 GUID（地图切换）会清空 `asset_cache`，若某 GUID
  的 `config_id` 变了（同 GUID 被新 prefab 复用）则丢弃该实体缓存并强制下一帧重读素材。重启采集器
  后该位置恢复为海底珊瑚（按默认装饰规则隐藏），不再出现白朱顶红。
- **事故与修复**：首版 `close()` 在 worker 退出前卸载 DLL，导致 19:57:53 游戏崩溃
  （`ppbridge.dll_unloaded`，BEX64/0xc0000005）。现已修复（worker 检查共享 stop、DLL 自固定、
  控制器等待 `state==0` 后再 unhook），并通过“读取→关闭→目标存活→重新注入→再读”回归。
- **另一条读取路径**：`NtSystemDebugControl(SysDbgReadVirtual)` 在本机返回
  `0xC0000354`（内核调试器未启用），运行时启用被拒，需 `bcdedit /debug on` + 重启，暂未采用。

## 实时地图

- 采集器：`live_collector.py`，默认 20 Hz 采集；**内置 HTTP 实时接口**（`--http-port 8791`），
  页面直接从内存读取当前帧，磁盘只按 `--write-hz`（默认 0.2 Hz）写 `state/live-latest.json` 快照，
  另每秒写轻量时间线，避免长时间挂机写盘膨胀。
- 独立备用服务器：`live_server.py`（只读 `live-latest.json`，用于外部消费/排查，非实时主路径）。
- 页面：`live_view.html`（2.5D 透视视图），每 150 ms 拉取 `/api/live`，自动刷新玩家、实体、矿物 hp、
  体力、分类统计；点击图例筛选类别，悬停显示图钉气泡或采集卡片，点击看详情。内置 HTTP 还提供
  `/icons/<file>`（原生图标）和 `/icons/manifest.json`（物品配置 → 图标文件映射）。
- **2.5D 交互**：透视投影（非正交，近大远小）；地形逐格按绝对高度层抬升为平顶台阶
  （侧壁使用**浅土色**，靠近顶面的 22% 高度有一条绿色草皮；顶面保持完整，不描边、不模糊、不内缩；**真正的悬崖顶圆角目前没有实现**——之前在 2D 地形上做的内缩/斜面圆角会产生白缝和穿模，已经撤回。要可靠做到圆角需要把地形整体改成连续 WebGL 高度网格），图标按深度投影并按透视比例缩放、悬浮在地形上；
  左键拖动旋转（水平跟手，上下调俯仰）、滚轮缩放、右键或 Shift+左键拖动平移；底边栏有
  旋转/俯仰/缩放/重置按钮和交互提示；右下角有指北针与当前旋转角；可选“全岛视角”或“跟随玩家”。
  顶栏新增“透视 / 正交”滑块开关：同时切换 2D 地形投影、WebGL 3D 模型投影矩阵、点击命中、缩放/平移和图标遮挡检测；切换时保持屏幕中心对应的地形点不变。
  **旋转/俯仰的轴心是当前视角中心**（屏幕中心地形点）：每次旋转/拖动/俯仰前用逆透视求出该点，
  旋转后调整 `cam.panX/panY` 把它继续钉在屏幕中心，而不是绕岛屿质心转。
  UI 色彩、圆角按钮、说明卡和层级关系为自行设计；图标为本项目手绘的内联 SVG，字体使用系统字体（Trebuchet MS / Microsoft YaHei UI）。
- **全屏布局**：地图 canvas 占满视口；顶栏、右侧边栏和底边栏都浮在地图上。右侧边栏保留
  图例/地形/玩家/选中对象/数据说明并可独立滚动；底边栏保留视角按钮、交互提示和折叠的
  “说明 · 数据来源 · 渲染规则”，窄屏时提示文字隐藏、760px 以下侧边栏收起。
  为看清高差，`height_unit = 2.0`（1 个高度级 = 2 格视觉高度；实际约 0.6 米/级，属 2 倍视觉夸张）。
- 地形数据：`state/terrain.json` 现包含 `grid_region`、`grid_types_b64`、`grid_heights_b64`
  （每格主导类型 0–5 与绝对高度级 0–8，供浏览器端 2.5D 渲染）、`grid_overlay_b64`
  （每格 TGrid overlay 低字节掩码。当前版本仅保留数据，不把它映射成路面材质；陆地按草地、作物格按深土显示），`island_bounds`（当前岛屿
  非海域包围盒）、`terrain_id`（地形内容哈希，页面据此自动换底图），以及 `image`（同一地形的俯视
  快照，`state/terrain_bg.png`）、`names`/`names_by_config`。渲染区域不再写死：由当前 TGrid 的
  非海域包围盒自动加 8 格边距得到（旧家岛约 313–522 × 124–267，别人地图为各自的实际范围）；
  地形基于实时 TGrid（832×416 类型层 + 833×417 高度层），不是旧 BlockTerrainInfo 区域缓存。
- **自动切换地图**：进入别人的地图后，`EntityManagerCore`/`PlayerSyncData`/`TGridCtrl` 会换成
  新对象，旧缓存地址会读到无效数据（日志 `active dictionary too large`）。采集器检测到这类
  对象失效异常后会自动执行：重新扫描世界对象 → 更新 discovery/player 地址 → 清空本图缓存 →
  重新读取当前 TGrid 高度层 → 重建 `terrain.json`。页面每 3 秒轮询 `/api/terrain`，发现
  `terrain_id` 变化后自动换地形、按新 `island_bounds` 重新取景；无需重启采集器或手动刷新。
  如果自动恢复失败（例如游戏正在加载或尚未进入世界），日志会有 `REBIND failed`，可手动执行
  `stop_live.ps1` → `discover_world.py` → `probe_terrain_live.py` → `build_terrain_height.py`
  → `start_live.ps1`。仅切换地图时，已运行的采集器不需要重启。
- 历史：`state/live-timeline.jsonl` 每秒一行（玩家、摘要、矿物状态）。

启动/停止（后台常驻，不依赖本会话）：

```powershell
powershell -ExecutionPolicy Bypass -File D:\DSHW\petitplanet-live\start_live.ps1
powershell -ExecutionPolicy Bypass -File D:\DSHW\petitplanet-live\stop_live.ps1
```

切换地图：不需要手动操作，采集器会自动重新绑定并重建地形（见上）。若想验证自动重新绑定路径，
可用 `live_collector.py --rebind-test 3` 启动测试用采集器：启动 3 秒后强制执行一次“重新发现 +
重建地形”，日志应依次出现 `REBIND start`、地形摘要、`REBIND ok`，实时帧继续更新。

游戏**进程重启**后，注入 bridge 会失效，需要先 `stop_live.ps1`，再 `discover_world.py`
更新 `state/discovery.json`，最后 `start_live.ps1`（游戏退出后采集器会报错或停止）。

## 模型与渲染方式

3D 模型与部分界面素材为第三方来源；地形渲染、地图数据采集与资源地图功能为本工具实现。第三方素材的授权与署名见 `THIRD_PARTY_NOTICES.md`。

- **界面/视觉**：奶油纸色底、浅色网格背景、圆角卡片、带描边的圆形视角按钮、暖色图钉气泡、
  顶部的“当前玩家”胶囊、底边栏和右侧可滚动信息栏。图例筛选、实体详情、玩家体力、容器内容
  和实时状态等资源地图功能全部保留。
- **模型**：第三方公开模型数据只作为几何来源，最终运行时文件是 `map-assets/models-3d.json`：
  145 个第三方几何经过重新配色/调整高度，加上 73 个自制作物模型、6 个自制区域/家具模型，共 224 个模型；当前地图
  实际使用约 100 个。`map-assets/site-map.json` 是游戏配置/资源 token → 模型 key 的映射，
  由实测的当前地图配置和组件名生成。第三方模型库没有农作物/矿物/礁石/玩法设施模型，因此作物为
  自制，矿物/礁石/玩法设施/角色保留原方块实现。
- **命中蒙版**：`map-assets/hitmasks/` 保留 8 方向透明 PNG（1744 张 + `manifest.json`），
  仅用于 alpha 命中测试；画面上的模型由 WebGL 实时几何显示，旋转时不会切换贴图。若 WebGL
  初始化失败，页面会退回旧的 2D 精灵显示方式（保底，不是主路径）。
- **素材处理**：树/灌木/花/建筑/家具的颜色做过色相/饱和度调整，树/花/家具的高度重新标定；
  不使用第三方 UI 图片和字体；原始下载、模型 bundle、字体/图标源文件均未保留在最终项目里。第三方模型经授权二次改绘；再分发前请核对上游许可。
- **未采用的编辑器逻辑**：地形高度笔刷/生成器、物品摆放、道路/河流工具、撤销重做、编辑器模式切换
  等都没有搬到本项目。

## 目录
## 目录

| 文件 | 作用 |
| --- | --- |
| `bridge/ppbridge.c` | 注入 DLL：hook 入口 + 共享内存批量读取 worker |
| `bridge/hook_bridge.py` | 注入控制器（窗口、hook、共享内存/事件、`read_many(strict=)`、干净卸载） |
| `bridge/build.bat` | MSVC 构建 `ppbridge.dll` |
| `live_snapshot.py` | 与旧 `snapshot.Snapshot` 兼容的读取外观（`read/u32/u64/modules/regions`） |
| `discover_world.py` | 堆扫描定位 `EntityManagerCore(2436)`/`PlayerSyncData(29948)`/`EntityData(35044)`，生成 `state/discovery.json`、`state/pointers.json` |
| `live_collector.py` | 实时采集器（玩家、全部 Transform、实体元数据、proto 状态、内置 HTTP 实时接口、时间线） |
| `live_view.html` | 实时 3D 模型 + 2.5D 地形地图页面（由采集器内置 HTTP 或独立 `live_server.py` 提供） |
| `live_view_2p5d.js` | 2D/WebGL 渲染与交互脚本源文件；已拼接到 `live_view.html` 的 `<script>` 内（改这个文件后需重新拼接，见 README 末） |
| `scan_sprites.py` | 用 AnimeStudio CLI 扫描全部 HYG 块，输出 `state/sprite-maps/*.json` 资源索引 |
| `extract_icons.py` | 从含 `UISprite/Load/Item` 的块导出全部图标 PNG，生成 `icons/manifest.json`（含清单映射与缺失列表） |
| `icons/` | 7,733 张图标 PNG（7,732 张提取 + 1 张补充）+ `manifest.json`；Collector 通过 `/icons/<file>` 提供 |
| `map-assets/` | 运行时素材：`models-3d.json`（224 个 3D 模型的部件/高度）、`site-map.json`（配置/token→模型 key）、`hitmasks/`（1744 张 alpha 命中蒙版 + manifest）、`vendor/three.min.js`；Collector 通过 `/map-assets/<path>` 提供 |
| `map-assets/models-3d.json` | 3D 运行时几何数据：145 个二次改绘的第三方模型 + 73 个自制作物模型 + 6 个自制模型（友邻中心/广场/星球树/码头/络米购物机/魔发星河画框），含每个模型的格高 `h`，部分含 `yawOffset` |
| `build_area_models.py` | 生成 6 个自制 3D 模型（友邻中心/广场/星球树/码头/络米购物机/魔发星河画框）并刷新 `site-map.json` 的 80046/80047/80005/20070/1450/2601 映射；以用户示例图和描述为参考的低多边形重建 |
| `map-assets/site-map.json` | 游戏当前地图的配置 id、资源 token 到 3D 模型 key 的映射（含作物） |
| `map-assets/hitmasks/` | 8 方向透明命中蒙版（不参与画面绘制，只做 alpha 命中；WebGL 失败时的 2D 保底显示也用它） |
| `map-assets/vendor/three.min.js` | 页面内 WebGL 渲染用的 Three.js（本地提供，不联网） |
| `state/sprite-maps/` | 2,029 个 HYG 块的资源索引（Sprite/Texture2D 等名称、容器、PathID、Offset） |
| `live_server.py` | 独立备用服务，读 `state/live-latest.json`（默认 8791，不与采集器内置接口同时用） |
| `start_live.ps1` / `stop_live.ps1` | 后台启动/停止采集器（含内置页面服务） |
| `probe_terrain_live.py` | 停止采集器后，定位实时游戏 `TGridCtrl` 并导出当前 TGrid 的地形格/顶点高度层/overlay/HeightMapNodeData 原始数组（含 833×417×2 的 `heightmap-levels.bin`） |
| `build_ui_data.py` | 从旧 live 数据与新图全量扫描构建 `asset_path/config → 中文名` 映射并合并回 `terrain.json`（保留地形图） |
| `build_terrain_height.py` | 用 `state/terrain-live/` 的 TGrid 类型层 + 顶点高度层生成绝对高度分层的 `state/terrain_bg.png`（无悬崖边线），写入 `terrain.json` 与 2.5D 所需的 `grid_*`/`height_unit`/`island_bounds`/`terrain_id`；渲染区域按非海域包围盒自动计算 |
| `world_ops.py` | 地图切换时由采集器进程内调用：重新发现当前 EntityManagerCore/PlayerSyncData，重读当前 TGrid 高度层，不额外开 bridge |
| `state/terrain-live/` | 实时 TGrid 原始数组：`tile-array.bin`、`overlay-array.bin`、`heightmap-levels.bin`（绝对高度层 833×417×2）、`height-a.bin`、`height-b.bin`、`probe.json` |
| `probe/game_probe.py` | 对游戏 attach，校验 PE、IL2CPP 指针、读取延迟、存活 |
| `probe/test_hook_bridge.py` | 良性窗口进程的注入/读取/关闭/重注入回归 |
| `probe/probe_regions.py` | 游戏堆区域与类布局探测 |
| `probe/hold_key.py` | 焦点激活 + 按键（受控验证用） |
| `state/` | discovery、pointers、terrain、live-latest、live-timeline、日志 |
| `README.md` | 本文件 |

## 已知限制

- 只覆盖当前已加载场景；未加载区域、室内、服务器隐藏状态不可见。
- 部分场景模型没有 `EntityData`，没有 hp/状态字段；资源中文名仍以资源路径为准。
- 采集非原子快照：读取跨对象时可能短暂不一致，已在代码中做身份校验与下帧重试。
- 对象池会复用地址；采集器对 `EntityData` 使用 GUID + 类指针校验，失配会重新解析/扫描。
- 容器内生物是按“容器家具资源名（`shengtai…gang`/`yugang`）+ 1 格内最近距离”匹配的，不是直接读
  游戏容器槽位；当前地图 8 个容器、7 只鱼/虫/蟹全部匹配。极端情况下贴着鱼缸飞过的自由生物也
  可能被误收进容器，后续若找到容器槽位/组件偏移会改为精确读取。
- 注入可能违反游戏条款并触发 HoYoProtect 检测/封号；用户已知情并要求继续，通道只读。
- 其他玩家如果在 discovery 之后才入场，Collector 需要用未知 avatar 的 GUID 扫一次堆来找
  `PlayerSyncData`（约数秒，只在该 GUID 首次出现时执行）；扫到后昵称每秒刷新。若扫描期间
  sync 昵称仍为空，会先显示“UID xxx/玩家”，等服务器同步昵称后自动更新。
- 只提取了 `UISprite/Load/Item` 图标；贝壳/海岸生物使用 `UISprite` 里的 CRE 图标，部分特殊
  海岸生物（如 42014 猫爪蛤）没有该目录图标，使用本地补充图标；42015/42016 映射原生贝壳图标，
  42017/42018 映射原生珊瑚枝图标；通用类别 SVG 仍是最终兜底。
- 3D 模型需要支持 WebGL 的浏览器；WebGL 初始化失败时会退回 2D 精灵（保留 8 方向贴图作为
  保底显示和命中蒙版）。3D 层目前只覆盖树、灌木、花、建筑、家具（含墙/栏杆/灯具/容器/坡道）、
  作物以及友邻中心/广场/星球树/码头；矿体、礁石、玩法设施、NPC/玩家仍是 2D 方块，鱼/虫/贝壳/
  珊瑚/物品仍是原生图标。
- 第三方模型库没有农作物模型，作物 3D 是本项目自制的，尺寸/造型按当前 18 个作物家族重画，不是
  第三方模型库原模型。
- 第三方模型库缺少友邻中心、友邻中心广场、星球树、码头、络米购物机、魔发星河画框的模型；这六个
  是依据用户示例图/描述和游戏布局手工重建的低多边形 3D 模型（不是从游戏网格直接导出），
  因此轮廓和细节是近似，不是 1:1。之前把 `youlinzhongxin`/`hexiayingdi` 映射到设施亭的错误
  映射已移除：80047→友邻中心、80046→广场、20070→星球树、80005→码头、1450→络米购物机、
  2601→魔发星河画框。`格连商店`/`码头`/`络米购物机`/`魔发星河画框` 等名称按用户确认覆盖；
  30274 空实体按雪人图标命名为“雪人”。1450 的生成图标行错误地指向 Cloud.png，已跳过该
  错误图标并回退家具图标。
- 世界原点 `(0,0,0)` 周围存在一批高 GUID（`3458764534…`）的 prefab/室内模板，包含 3 个
  80065 格连商店副本、4 个友邻中心模板和百余个场景摆件；它们不是实际地图实体，已按
  “高 GUID + 世界原点 3 格内”过滤。真正的格连商店是 (353,187) 的 80039；真正友邻中心是
  (423.49,228.47) 的 80047；没有对商店内部做额外隐藏（之前那条判断已撤回）。
- 码头区域不显示 `Car_Dock`、`GameplayEntity_Station_management`、`Station_stationsignboard`、
  `Station_seasonentry`、`Station_liwutai`、`Station_jianmianlijia`（这些在游戏截图里并不以
  悬浮桌子的形态出现），也不显示 150363（`2478_Furn_1502bigua_shiheyigongjujia`）和 20025
  （`xiaofenbobodanhao`）——用户确认二者不可交互、不参与玩法；码头甲板上的其它家具/物品统一
  抬到甲板高度 0.96，避免被码头模型盖住或浮在海面。码头模型按游戏截图保持“北侧窄栈桥接
  沙滩、南侧宽平台+蓝灯”的原生朝向。
- 3D 模型与命中蒙版共用高度；如果以后修改 `models-3d.json` 的 `h`，要同步调整
  `hitmasks/manifest.json` 的对应高度，否则悬停命中会偏移。

## 快速使用

```powershell
# 游戏已在世界中运行
powershell -ExecutionPolicy Bypass -File D:\DSHW\petitplanet-live\start_live.ps1
# 浏览器会自动打开 http://127.0.0.1:8791/ ；也可手动打开
```

扫描/提取图标（只读游戏资源块，不需要停止采集器）：

```powershell
C:\Python314\python.exe D:\DSHW\petitplanet-live\scan_sprites.py
C:\Python314\python.exe D:\DSHW\petitplanet-live\extract_icons.py
# 输出 icons/*.png 与 icons/manifest.json；分析/测试条目不阻碍地图常驻
# 42014 猫爪蛤使用 icons/42014_maozhuage.png 本地补充图标
```

重建地形底图 / 名称映射（游戏需在世界中；TGrid 提取时采集器必须停止）：

```powershell
powershell -ExecutionPolicy Bypass -File D:\DSHW\petitplanet-live\stop_live.ps1
C:\Python314\python.exe D:\DSHW\petitplanet-live\probe_terrain_live.py
C:\Python314\python.exe D:\DSHW\petitplanet-live\build_ui_data.py
C:\Python314\python.exe D:\DSHW\petitplanet-live\build_terrain_height.py
powershell -ExecutionPolicy Bypass -File D:\DSHW\petitplanet-live\start_live.ps1
```

开发/复现：

```powershell
C:\Python314\python.exe D:\DSHW\petitplanet-live\probe\game_probe.py
C:\Python314\python.exe D:\DSHW\petitplanet-live\discover_world.py
C:\Python314\python.exe D:\DSHW\petitplanet-live\live_collector.py --duration 10
C:\Python314\python.exe D:\DSHW\petitplanet-live\live_collector.py --http-port 8791
# 备用：只读已落盘快照（非实时）
C:\Python314\python.exe D:\DSHW\petitplanet-live\live_server.py 8791
```

> 注意：`build_ui_data.py` 只更新名称映射，不再覆盖 `terrain.json` 中的实时地形图；
> 若没有跑过 `probe_terrain_live.py`，`terrain.json` 里没有底图，页面会以内联海洋色兜底。

修改 2.5D 脚本后，需要把它重新拼接到 `live_view.html` 的 `<script>` 内（页面由采集器
直接从磁盘读取，无需重启采集器，刷新浏览器即可）：

```powershell
C:\Python314\python.exe -c "from pathlib import Path; p=Path(r'D:\DSHW\petitplanet-live\live_view.html'); s=p.read_text(encoding='utf8'); js=Path(r'D:\DSHW\petitplanet-live\live_view_2p5d.js').read_text(encoding='utf8'); a=s.index('<script>')+len('<script>'); b=s.index('</script>',a); p.write_text(s[:a]+'\n'+js+'\n'+s[b:],encoding='utf8'); print('spliced')"
```

调试入口（不写入任何数据）：`http://127.0.0.1:8791/?selftest=1` 会自动模拟一次悬停+点击（默认
选中矿体）；`?selftest=crop`、`?selftest=reef`、`?selftest=otherplayer`、`?selftest=boat`、
`?selftest=station` 可分别验证农作物中文名、礁石洞/大礁石归属、其他玩家标记、船只、礼物台/见面礼架；
`?selftest=cane`、`?selftest=crab`、`?selftest=isopod`、`?selftest=flower`、`?selftest=furniture`
用于核对蚕蛾、红石蟹、小丑鼠妇、花卉、家具名称。
`?yaw=70&pitch=45` 指定初始视角；`?extent=follow` 初始跟随玩家；
`?fx=<Gx>&fy=<Gy>&zoom=<像素/格>` 可放大检查某块地形（例如河流瀑布 `fx=382.5&fy=227.5&zoom=14`）。
