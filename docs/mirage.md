# Mirage 城市夜光兼容

ReCity 在飞行场景里按实际楼体生成一张灰度遮罩。Mirage 的兼容着色器用它削弱已建成街区下方的地表夜光，ReCity 的路灯、窗灯、地标照明和玻璃反射仍由各自的材质绘制。

## 生效条件

- 需要 Sol Real 地球、启用了夜间发光层的 Mirage 和匹配当前 Mirage 版本的着色器。ReCity 的其他功能可以独立于 Mirage 运行。
- 此源码树中提供本地构建脚本，ReCity ZIP 不会改写 Mirage。直接使用原版 Mirage 资源包时，地表夜光仍会与模型灯光重叠。
- 本机测试目标为 Windows Direct3D 11 和 Unity 2019.4.18f1。此处使用的 Mirage 工程仅构建 D3D11，原安装包还包含 Vulkan。如果要改用 Vulkan，请先恢复原资源包。
- 兼容层只处理夜间模式。它不改动基础影像、高度、法线、云层和地形阴影。恒亮的熔岩与白天发光层按原设置绘制。

## 覆盖与更新

普通建筑按外轮廓和内院填充，地标依远景三角网格投影，因此桥面、环形建筑和实体楼房可分别处理。常规楼体外约 9 米仍然全遮，到约 32 米渐变回原夜光。小型建筑的渐变带更窄。像素宽度随加载范围变化，边缘会有数米偏差。公园和水面若无建筑覆盖会保留 Mirage 本身的表现。

相机目标附近的地块在同一张纹理上绘制。远距离 ReCam 拍摄以取景目标附近的地块为主，不把分隔数十公里的两个城市压在同一张图中。新增、替换或移除地块，隐藏普通楼房，或完全摧毁及修复建筑后，后台工作线程会更新覆盖。局部受损仍保留楼体对应的遮罩。关闭城市、进入地图、切换天体或离开飞行场景时立即解除遮罩。

## 从本地源码构建与回退

下载 [ReCity 1.1.1 源码](https://github.com/MangoTechKSP/ReCity/archive/refs/tags/1.1.1.zip)，并准备与所装 Mirage 版本相同的 Unity 源工程。解压后在 ReCity 源码根目录运行[构建脚本](https://github.com/MangoTechKSP/ReCity/blob/1.1.1/tools/mirage-coverage.ps1)。将源工程和 Unity 路径替换为本机对应的位置。脚本只操作新建的临时工程。

```powershell
.\tools\mirage-coverage.ps1 -UpstreamRoot ..\Mirage-eox-tls -Unity 'E:\MangoTech\unity\2019.4.18f1\Editor\Unity.exe'
```

输出目录中的 `AssetBundles/StandaloneWindows/MirageTerrain-windows.unity3d` 是本地兼容包。可将构建时生成的临时工程目录作为 `-PatchedProject` 传给 `tools/mirage-check.ps1`，在编辑器中核对程序加载、地表投影、昼夜门控和退出还原。生成的灰度图中黑色表示遮住 Mirage，白色表示保留。

退出 KSP 后先将原 `GameData/Mirage/Shaders/MirageTerrain-windows.unity3d` 备份到 GameData 之外，再用构建产物替换同名文件。不要把两个 Windows 版本同时留在着色器目录。回退时退出 KSP 并恢复备份文件即可。升级 Mirage 后应使用匹配新版本的源码重新构建。

## 游戏内检查

1. 在夜间飞到陆家嘴或曼哈顿中城。观察地块加载前后的地面和临近河道，确认楼下的大块泛光逐渐消失，窗格和路灯继续显示。
2. 关闭普通建筑，检查地标下方仍有遮罩。关闭城市后，原有地表夜光应恢复。
3. 打开地图再返回飞行场景，检查地图没有残留的暗块。地形与其它发光层应与原设置一致。
