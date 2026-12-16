# VRAMRun

GPU のメモリを空けたいときに、使用量の多いプロセスを探して終了できる Windows 用アプリです。PowerToys Run から呼び出し、キーボードだけで操作できます。ウィンドウを閉じるとアプリも終了します。

## インストール

Windows 11 x64 と [.NET 10 Desktop Runtime（x64）](https://dotnet.microsoft.com/ja-jp/download/dotnet/10.0) を使用します。

1. [最新版の VRAMRun.exe](https://github.com/ryoha000/VRAMRun/releases/latest/download/VRAMRun.exe) をダウンロードして、使いたい場所に保存します。
2. エクスプローラーで `%APPDATA%\Microsoft\Windows\Start Menu\Programs` を開き、保存した exe へのショートカットを `VRAMRun` という名前で作成します。
3. PowerToys Run で `VRAMRun` と入力して Enter を押します。候補に出ないときは、PowerToys Run の「プログラム」でスタートメニューの検索が有効か確認してください。exe を直接起動することもできます。

## 操作

起動すると専用ビデオメモリの容量が最も大きい GPU を選び、使用量の多い順にプロセス名、PID、使用量を表示します。最初の行が選択された状態で開きます。

| キー | 動作 |
| --- | --- |
| ↑ / ↓ | プロセスの選択 |
| Enter / Delete | 選択したプロセスの終了確認を開く |
| →、続けて Enter | 確認画面で「強制終了」を選び、実行 |
| Esc | 確認をキャンセル。一覧ではアプリを閉じる |
| F5 | 一覧を更新。同じプロセスが残っていれば選択を維持 |
| Ctrl + G | GPU の選択メニューを開く。複数の GPU がある場合のみ |

**強制終了すると未保存の作業は失われます。** 確認画面では「キャンセル」が初期選択です。対象は選んだ PID のみです。同じ名前のプロセスや子プロセスをまとめて終了する機能はありません。アプリによってはプロセスが自動で再起動します。

## 表示の読み方

- 使用量は [D3DKMTQueryVideoMemoryInfo](https://learn.microsoft.com/windows-hardware/drivers/ddi/d3dkmthk/ns-d3dkmthk-_d3dkmt_queryvideomemoryinfo) が返す、選択した GPU のローカルメモリの `CurrentUsage` です。単位は MiB（1,048,576 バイト）で、バーは一覧の最大値を基準にしています。
- 一覧は起動時、F5、GPU 切り替え時、終了処理後に更新されます。選択中の行が自動で移動することはありません。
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

通常のテストは並び順と終了時の照合を検証します。終了対象にはテストが起動した専用の子プロセスを使用します。`--gpu` を付けると実機の GPU を列挙し、上位のプロセス名、PID、使用量をコンソールに表示します。
