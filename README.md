# CodingRiver Map Regions

Unity 2022.3 Built-in Render Pipeline 用的区域状态填色、Mesh 轮廓与 Sprite 边框。

## 区域状态

创建 `RegionStateMask`，使用 `SetCellState`、`Fill` 修改状态后统一调用 `Apply()`。通过 `RegionStateOverlayRenderer.Bind(mask)` 绑定到使用 `RegionStateOverlay.mat` 的 UV 平面。地面与小地图可以共用同一份数据。遮罩由调用方释放。

```csharp
mask = new RegionStateMask(new RectInt(0, 0, 150, 150));
mask.Fill(mask.Bounds, RegionState.Hazard);
mask.Fill(new RectInt(15, 20, 90, 70), RegionState.Safe);
mask.Apply();
groundRenderer.Bind(mask);
minimapRenderer.Bind(mask);
```

材质可配置安全区、预警区与危险区的填色、线色和预警闪烁。状态字段按三个可见状态和空白编码，宿主可在玩法层映射自定义状态。

## 网格边界

在 MeshRenderer 上指定 `RegionOutlineMesh.mat` 后添加 `MeshRegionOutlineRenderer`。轮廓坐标按格子计算，组件 Transform 控制局部 XZ 面的位置和朝向。

```csharp
border.SetCells(territoryCells);
border.SetStyle(Vector2.one, 0.25f, Color.cyan, 1f);
border.Rebuild();
```

通过 `SetContours` 接收已生成的轮廓。轮廓以独立的闭合环传入，结尾省略重复的起点。外环逆时针、孔洞顺时针。可用 `SetFarStyle` 和 `SetFarLod` 配置远近表现。

## Sprite 边框

给 `SpriteRegionOutlineRenderer` 指定直线、内角和外角 Sprite。使用 `GridContourBuilder.Build(cells)` 计算正交轮廓，再调用 `SetContours` 更新。线宽、颜色、格子尺寸和排序顺序可以通过 `SetStyle` 调整。

在 Package Manager 的 Samples 中导入 **Map Regions Samples**，一次取得「03 大逃杀区域线」「04 联盟领土划线」「06 内城街区边界」。在导入目录中打开对应场景，进入 Play Mode 查看中文操作界面。

## 安装

可以从 Package Manager 选择 Add package from disk 并打开本仓库的 `package.json`，也可使用有权限访问的 Git URL。

`https://github.com/codingriver/mapregions.git#main`
