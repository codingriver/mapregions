# CodingRiver Map Regions

适用于大逃杀圈区、联盟领土和内城街区的 Unity 渲染组件。区域状态遮罩用于地面和小地图的填色与边线，Mesh 用于领土轮廓，Sprite 用于需要独立直线和内外角样式的街区边界。项目提供格子状态、领土格子或轮廓数据。

- UPM 包 ID 为 `com.codingriver.mapregions`，当前版本为 `0.1.1`。
- Unity 版本基线为 `2022.3`。演示场景已有 Built-in Render Pipeline 和 URP 14.0.12 通用渲染器的验证记录。
- C# 命名空间与运行时程序集均为 `CodingRiver.MapRegions`，可独立安装。

## 安装

在 Unity 打开 **Window → Package Manager**，选择 **+ → Add package from git URL…**，输入以下地址。私有仓库需要当前 Git 客户端具备读取权限。团队需要固定版本时，可以把 `#main` 改为 `#` 加目标提交 SHA。

```text
https://github.com/codingriver/mapregions.git#main
```

已有本地仓库时，选择 **+ → Add package from disk…** 并打开包根目录的 `package.json`。

## 运行样例

在 Package Manager 选中 **CodingRiver Map Regions**，从 **Samples** 导入 **Map Regions Samples**。一次导入即包含以下三个场景。到 `Assets/Samples/CodingRiver Map Regions/0.1.1/Map Regions Samples` 打开对应的 `.unity` 文件，进入 Play Mode 后按中文界面操作。

| 场景 | 可体验的功能 |
| --- | --- |
| [03_BattleRoyaleRegionOverlay](Samples~/03_BattleRoyaleRegionOverlay/README.md) | 推进圈区阶段，对比地面、小地图和可选网格边界 |
| [04_AllianceTerritoryOutline](Samples~/04_AllianceTerritoryOutline/README.md) | 查看独立地块和内孔、合并与拆分领土、切换远近轮廓 |
| [06_CityDistrictOutline](Samples~/06_CityDistrictOutline/README.md) | 逐区占领、观察红绿 Sprite 边界的合并、重置占领进度 |

## 区域状态

让地面和小地图的 UV 对应同一片格子范围，为两处 `MeshRenderer` 配置 `RegionStateOverlay.mat` 和 `RegionStateOverlayRenderer`。创建 `RegionStateMask`，用 `SetCellState`、`SetCellStates` 或 `Fill` 批量修改格子，再调用 `Apply()` 上传。两个渲染器可以绑定同一个遮罩。

```csharp
var mask = new RegionStateMask(new RectInt(0, 0, 150, 150));
mask.Fill(mask.Bounds, RegionState.Hazard);
mask.Fill(new RectInt(15, 20, 90, 70), RegionState.Safe);
mask.Apply();
groundRenderer.Bind(mask);
minimapRenderer.Bind(mask);
```

业务状态可映射到 `Empty`、`Safe`、`Warning` 和 `Hazard`。填色、线色和预警闪烁由材质配置。调用方持有遮罩，结束使用时先对仍在绑定它的渲染器调用 `Bind(null)`，再调用 `mask.Dispose()`。

## Mesh 轮廓

在 `MeshRenderer` 上指定 `RegionOutlineMesh.mat`，添加 `MeshRegionOutlineRenderer`。组件在局部 XZ 平面绘制轮廓，使用 Transform 对齐地图的位置和朝向。`SetCells` 从占用格子构建外环和孔洞。仅在角点相接的格子生成独立轮廓。

```csharp
border.SetCells(territoryCells);
border.SetStyle(Vector2.one, 0.25f, Color.cyan, 1f);
border.Rebuild();
```

已有轮廓时可以调用 `SetContours`。在输入的 `Vector2` 坐标系中，外环逆时针，孔洞顺时针，闭合边由组件生成。修改数据或样式后调用 `Rebuild()`。用 `SetFarStyle` 配置远景材质与线宽倍率，再由项目按视距或缩放调用 `SetFarLod`。

## Sprite 边框

给 `SpriteRegionOutlineRenderer` 配置包内 `CityOutlineSegment`、`CityOutlineOuterCorner` 和 `CityOutlineInnerCorner` 三张 Sprite。用 `SetStyle` 设置格子尺寸、线宽、颜色和排序顺序，再用 `GridContourBuilder.Build(cells)` 计算正交轮廓并调用 `SetContours` 绘制。若使用自定义 Sprite，可参照包内贴图的朝向和导入枢轴设置，以对齐直线与拐角。

## 从旧包 ID 迁移

用 `com.codingriver.mapregions` 替换项目清单中的 `com.codingriver.map-regions` 依赖，并更新脚本或工具内硬编码的 `Packages/` 路径。此次包 ID 改名保留了资源 GUID。若从更早的资源重命名前版本迁移，可对照[资产迁移表](Documentation~/AssetMigration.json)核查资源路径、GUID 和脚本类型。

## 资源来源

联盟领土描边纹理和三张内城边界 Sprite 由几何公式生成。生成方式、部分 Shader、材质和 Prefab 的来源，以及样例字体的 SIL Open Font License 见[纹理与资源来源说明](Documentation~/TextureProvenance.md)。版本记录见 [CHANGELOG](CHANGELOG.md)。
