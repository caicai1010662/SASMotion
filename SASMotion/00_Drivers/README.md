# Drivers（驱动程序）

## 概述
本文件夹保存项目运行所需的第三方 DLL：
- `ftcoreimc.dll`：原生 C++ 实现的本地库（native）。
- `ftcoreimccs.dll`：基于 C# 的托管封装/绑定（managed）。

整个项目基于上述两个库构建：一般通过引用 `ftcoreimccs.dll`（托管层）在托管代码中调用，托管层在运行时会依赖并加载 `ftcoreimc.dll`（本地层）。

## 目录结构（示例）
- `ftcoreimc.dll` — 本地（C++）库，必须与可执行文件同位数（x86/x64）。
- `ftcoreimccs.dll` — 托管（C#）库，可直接在项目中引用。

## 引用与部署建议
- 在 .NET 项目中引用 `ftcoreimccs.dll`（Add Reference 或 PackageReference）。
- 确保 `ftcoreimc.dll` 在运行目录（输出目录）可被加载。可在项目文件中添加复制规则。