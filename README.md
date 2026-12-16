<p align="center">
  <img src="docs/banner.svg" alt="VRAMRun" width="100%">
</p>

<p align="center">
  <a href="https://github.com/ryoha000/VRAMRun/releases/latest"><img src="https://img.shields.io/github/v/release/ryoha000/VRAMRun?style=flat-square&amp;color=89eed2&amp;labelColor=353438" alt="Latest release"></a>
  <a href="https://github.com/ryoha000/VRAMRun/actions/workflows/windows.yml"><img src="https://github.com/ryoha000/VRAMRun/actions/workflows/windows.yml/badge.svg?branch=main" alt="Windows build and tests"></a>
  <img src="https://img.shields.io/badge/Windows_11-x64-89eed2?style=flat-square&amp;labelColor=353438" alt="Windows 11 x64">
  <img src="https://img.shields.io/badge/.NET-10-89eed2?style=flat-square&amp;labelColor=353438" alt=".NET 10">
</p>

<p align="center">
  <strong>VRAM を使っているプロセスを、キーボードで選んで終了。</strong><br>
  PowerToys Run から呼び出せる、常駐不要の Windows アプリです。
</p>

<p align="center">
  <a href="https://github.com/ryoha000/VRAMRun/releases/latest/download/VRAMRun.exe"><strong>VRAMRun.exe をダウンロード</strong></a>　·　
  <a href="#セットアップ">セットアップ</a>　·　
  <a href="#キー操作">キー操作</a>　·　
  <a href="README.en.md">English</a>
</p>

<p align="center">
  <img src="docs/preview.png" width="690" alt="VRAM 使用量順の一覧で3件をチェック。合計 7.0 GiB">
  <br><sub>サンプルデータを使った実際のアプリ画面です。</sub>
</p>

## 使い方

1. PowerToys Run に `VRAMRun` と入力し、<kbd>Enter</kbd> で起動します。
2. VRAM 使用量の多い順に並んだ一覧から、<kbd>↑</kbd> <kbd>↓</kbd> または <kbd>W</kbd> <kbd>S</kbd> で対象を選びます。
3. **複数選ぶとき**は <kbd>Space</kbd> でチェックして次の行へ進みます。下部に選択件数と使用量の合計が表示されます。1件だけならチェックせずに次へ進めます。
4. <kbd>Enter</kbd> で対象の名前と PID を確認します。チェックがあればその行だけが対象です。チェックがなければカーソルのある1件が対象です。
5. <kbd>→</kbd> で「まとめて終了」または「強制終了」を選び、<kbd>Enter</kbd> で確定します。確認は1回です。

> [!WARNING]
> 強制終了すると未保存の作業は失われます。確認画面では「キャンセル」が最初に選ばれます。同名のプロセスが複数あっても、終了するのは選んだ PID だけです。

<p align="center">
  <img src="docs/confirm.png" width="552" alt="プロセス名、PID、VRAM 使用量を表示する強制終了の確認画面">
</p>

## セットアップ

Windows 11 x64 と [.NET 10 Desktop Runtime（x64）](https://dotnet.microsoft.com/ja-jp/download/dotnet/10.0) が必要です。

1. [最新版の VRAMRun.exe](https://github.com/ryoha000/VRAMRun/releases/latest/download/VRAMRun.exe) を保存します。ダブルクリックで直接起動できます。
2. PowerToys Run から使う場合は、エクスプローラーで `%APPDATA%\Microsoft\Windows\Start Menu\Programs` を開き、保存した exe へのショートカットを `VRAMRun` という名前で作成します。

候補に出ない場合は、PowerToys Run の「プログラム」でスタートメニューの検索が有効か確認してください。配布ファイルの SHA-256 は[リリースノート](https://github.com/ryoha000/VRAMRun/releases/latest)にあります。

## キー操作

| キー | 動作 |
| --- | --- |
| <kbd>↑</kbd> <kbd>↓</kbd> または <kbd>W</kbd> <kbd>S</kbd> | カーソルを上下に移動 |
| <kbd>Space</kbd> | チェックを切り替えて次の行へ移動。マウスでは左端のチェックボックスで切り替え |
| <kbd>Enter</kbd> または <kbd>Delete</kbd> | 終了の確認を開く。行のダブルクリックでも開けます |
| <kbd>←</kbd> <kbd>→</kbd> | 確認画面でキャンセルと強制終了を切り替える |
| <kbd>Esc</kbd> | 確認中はチェックを維持して一覧に戻る。一覧ではチェックを全解除し、未選択なら閉じる |
| <kbd>F5</kbd> | 使用量を更新。選択中のプロセスが残っていれば選択を維持 |
| <kbd>Ctrl</kbd> + <kbd>G</kbd> | GPU を切り替えてチェックを全解除。複数の GPU がある場合のみ |

確認画面で対象が多い場合は <kbd>↑</kbd> <kbd>↓</kbd> でスクロールできます。終了できないプロセスがあっても残りの処理は続け、最後にエラーをまとめて表示します。

## 表示の読み方

専用ビデオメモリの容量が最大の GPU が最初に選ばれます。ヘッダーの GPU 名をクリックすると切り替えられます。

- 使用量は [D3DKMTQueryVideoMemoryInfo](https://learn.microsoft.com/windows-hardware/drivers/ddi/d3dkmthk/ns-d3dkmthk-_d3dkmt_queryvideomemoryinfo) が返す、選択した GPU のローカルメモリの `CurrentUsage` です。単位は MiB（1,048,576 バイト）で、バーは一覧の最大値を基準にしています。
- 一覧は起動時、F5、GPU 切り替え時、終了処理後に更新されます。一覧を見ている間に自動で並べ替えることはありません。
- 使用量が 0 のプロセス、情報を取得できないプロセス、VRAMRun 自身は表示しません。ドライバーの使用分や共有リソースなどにより、表示値の合計は GPU 全体の使用量や終了後に解放される量と異なる場合があります。統合 GPU ではローカルメモリがシステム RAM に含まれる場合があります。
- Windows の重要なプロセスや別セッションのプロセスは終了対象から除外します。終了前には起動時刻と実行ファイルのパスを再照合します。管理者権限への昇格は行いません。

## ソースからのビルド

Windows x64 と .NET 10 SDK が必要です。リポジトリのルートで PowerShell を開きます。

```powershell
dotnet run --project src
```

次のスクリプトはリリース版をビルドし、現在のユーザー用に exe とスタートメニューのショートカットを配置します。更新するときは VRAMRun を閉じてから再実行してください。

```powershell
.\install.ps1
```

アンインストールするには、アプリを閉じて `%LOCALAPPDATA%\Programs\VRAMRun\VRAMRun.exe` と `%APPDATA%\Microsoft\Windows\Start Menu\Programs\VRAMRun.lnk` を削除します。

## テスト

```powershell
dotnet run --project tests
dotnet run --project tests -- --gpu
```

通常のテストは並び順と終了時の照合を検証します。一括終了のテストには専用の子プロセスを2件使用します。`--gpu` を付けると実機の GPU を列挙し、上位のプロセス名、PID、使用量をコンソールに表示します。

README の画像を再作成するには、リポジトリのルートで以下を実行します。実行中のプロセス情報は使いません。

```powershell
dotnet run --project tests -- --screenshots docs
```

## フィードバック

[Issue を作成](https://github.com/ryoha000/VRAMRun/issues/new)するときは、Windows のバージョン、GPU 名、再現手順を添えてください。画面を共有する場合は、プロセス名やファイルパスに個人情報が含まれていないか確認してください。
