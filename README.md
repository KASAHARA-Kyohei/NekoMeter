# NekoMeter

Windows 11 向けの C# / .NET 8 / WPF 常駐アプリです。  
CPU 使用率とメモリ使用率を、タスクトレイの通知領域アイコンと小さなオーバーレイウィンドウに表示します。

## 動作環境

- Windows 11
- Visual Studio 2022
- .NET 8 SDK
- x64

実行だけを行う配布先 PC では、配布方法によって必要条件が変わります。

- 自己完結配布: .NET ランタイム不要
- Framework-dependent 配布: `.NET 8 Desktop Runtime (x64)` が必要

## 使用ライブラリ

- `Hardcodet.NotifyIcon.Wpf`

## プロジェクト構成

```txt
NekoMeter/
├─ README.md
├─ NekoMeter.sln
└─ NekoMeter/
   ├─ App.xaml
   ├─ App.xaml.cs
   ├─ MainWindow.xaml
   ├─ MainWindow.xaml.cs
   ├─ SystemMonitorService.cs
   ├─ Models/
   │  └─ SystemStatus.cs
   └─ NekoMeter.csproj
```

## Visual Studio 2022 での実行手順

1. `NekoMeter.sln` を Visual Studio 2022 で開きます。
2. スタートアッププロジェクトが `NekoMeter` になっていることを確認します。
3. ソリューション構成を `Debug`、プラットフォームを `x64` にします。
4. NuGet パッケージの復元が走らない場合は、ソリューションを右クリックして `NuGet パッケージの復元` を実行します。
5. `F5` または `Ctrl + F5` で起動します。

## 起動後の動作

- 起動時に通常のメインウィンドウは表示されません
- タスクトレイに常駐します
- 1 秒ごとに CPU 使用率とメモリ使用率を更新します
- タスクトレイアイコンを右クリックするとメニューが表示されます

右クリックメニュー:

- `表示`: オーバーレイウィンドウを表示
- `非表示`: オーバーレイウィンドウを非表示
- `終了`: アプリを完全終了

注意:

- オーバーレイ右上の `×` を押してもアプリは終了せず、非表示になります
- 完全終了はタスクトレイメニューの `終了` から行ってください
- 起動直後の CPU 表示は初回サンプル取得の都合で一時的に `--%` になることがあります

## NuGet パッケージのインストール

Visual Studio のパッケージ マネージャー コンソール:

```powershell
Install-Package Hardcodet.NotifyIcon.Wpf -Version 2.0.1
```

CLI:

```powershell
dotnet add .\NekoMeter\NekoMeter.csproj package Hardcodet.NotifyIcon.Wpf --version 2.0.1
```

## ビルド手順

Visual Studio 2022 からビルド:

1. `ビルド` メニューを開きます
2. `ソリューションのビルド` を実行します

CLI 例:

```powershell
dotnet build .\NekoMeter\NekoMeter.csproj -c Release
```

## 配布方法

### 1. おすすめ: 自己完結配布

配布先 PC に .NET ランタイムが入っていなくても動かしたい場合はこちらがおすすめです。

```powershell
dotnet publish .\NekoMeter\NekoMeter.csproj -c Release -r win-x64 --self-contained true
```

出力先の例:

```txt
NekoMeter\bin\Release\net8.0-windows\win-x64\publish\
```

この `publish` フォルダごと ZIP にして配布できます。

### 2. 軽量: Framework-dependent 配布

配布先 PC に `.NET 8 Desktop Runtime (x64)` が入っている前提なら、サイズを小さくできます。

```powershell
dotnet publish .\NekoMeter\NekoMeter.csproj -c Release -r win-x64 --self-contained false
```

この場合は配布先に `.NET 8 Desktop Runtime (x64)` のインストール案内も添えてください。

### 3. インストーラー化したい場合

まずは `publish` フォルダの ZIP 配布で十分です。  
あとから必要になれば、次の方法に拡張できます。

- MSIX
- Inno Setup
- WiX

最初の段階では、保守しやすさの面でも ZIP 配布がシンプルです。

## 配布時の案内文の例

```txt
1. ZIP を展開してください
2. NekoMeter.exe を起動してください
3. 起動後はタスクトレイに常駐します
4. 表示したい場合はタスクトレイアイコンを右クリックして「表示」を選んでください
5. 終了したい場合はタスクトレイメニューの「終了」を選んでください
```

## よくあるエラーと対処法

### `dotnet` コマンドが見つからない

原因:

- .NET SDK が未インストール
- PATH が通っていない

対処:

- Visual Studio 2022 からビルドする
- もしくは `C:\Program Files\dotnet\dotnet.exe` を直接使う

### NuGet パッケージの復元に失敗する

原因:

- ネットワーク制限
- NuGet ソース設定の問題

対処:

- Visual Studio で `NuGet パッケージの復元` を実行
- `nuget.org` が有効になっているか確認

### 起動してもウィンドウが見えない

原因:

- 仕様です

対処:

- タスクトレイアイコンを右クリックして `表示` を選んでください

### アプリが終了しない

原因:

- オーバーレイの `×` は非表示動作になっています

対処:

- タスクトレイメニューの `終了` を使用してください

### タスクトレイに見当たらない

原因:

- 通知領域の隠しアイコン側に入っている

対処:

- Windows 11 の通知領域の `^` を開いて確認してください

## 補足

- CPU 使用率は安定性を優先して `GetSystemTimes` ベースで取得しています
- メモリ使用率は `Microsoft.VisualBasic.Devices.ComputerInfo` を使用しています
- アプリ終了時には Timer 停止、NotifyIcon の非表示と Dispose、監視サービスの解放を行います
