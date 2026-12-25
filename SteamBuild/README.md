# Steam へのアップロード（Windows 版）

Steam に出すのは Windows 版だけ。Mac の Unity で Windows 向けにビルドし、Mac から SteamPipe で上げる。

- AppID：5732400（Dead Friendly）
- depot：5732401（Windows）。Steamworks の「SteamPipe → Depots」の番号と違ったら、2 つの `.vdf` を直す
- 道具：Steamworks SDK（`/Volumes/SSD1/works/sdk/tools/ContentBuilder/builder_osx/steamcmd.sh`）

## 1. ビルドする

1. Unity の Build Profiles で Windows を選び、**Development Build のチェックを外す**（入れたままだと、デバッグメニューが出る）。
2. `/Volumes/SSD1/works/builds/DeadFriendly/` の下に、版ごとのフォルダ（例：`DeadFriendly_win_ve001`）を作って出力する。
3. 新しいフォルダ名にしたら、`depot_build_5732401.vdf` の `LocalPath` と、`app_build_5732400.vdf` の `Desc` を変える。

上げないもの（`depot_build_5732401.vdf` の `FileExclusion` で外している）：`…_BurstDebugInformation_DoNotShip`、`.DS_Store`、`steam_appid.txt`、`.pdb`。

## 2. Windows で Steam を通さずに試すとき

`SteamManager` は、Steam を通さずに起動されると Steam から起動し直そうとして、ゲームを閉じる（`RestartAppIfNecessary`）。Steam にまだビルドが無いと、そのまま閉じて終わる。

試すときだけ、exe と同じフォルダに `steam_appid.txt`（中身は `5732400` だけ）を置く。置くと Steam からの起動し直しをせず、そのまま動く。このファイルは上げない（`FileExclusion` で外してある）。ただし、Mac のビルドのフォルダには置かず、Windows の PC にコピーしたほうにだけ置く。2026-12-13 の最初のアップロード（BuildID 27358123）では、外す指定が `steam_appid.txt` のままだったので外れずに上がった。`*steam_appid.txt` に直した。

## 3. 上げる

```bash
/Volumes/SSD1/works/sdk/tools/ContentBuilder/builder_osx/steamcmd.sh +login <Steamworks のアカウント名> +run_app_build /Volumes/SSD1/works/repo/ShapeBuster/SteamBuild/app_build_5732400.vdf +quit
```

- パスワードと Steam Guard のコードは、steamcmd に聞かれたら自分で入れる。
- 終わると「Successfully finished AppID 5732400 build (BuildID …)」と出る。

## 4. Steamworks で出す

1. 「SteamPipe → Builds」で、上げたビルドを選び、ブランチに出す（発売前なので、default に出しても一般の人には見えない）。
2. 「インストール → 一般」の起動オプションに、`Dead Friendly.exe`（OS：Windows）を入れて公開する。
3. Windows の PC の Steam で入れて起動し、下の確認をする。

## 5. Windows での確認（5 分遊ぶ）

- [ ] 起動して、タイトルが出る（Unity のロゴは出ない）
- [ ] タイトルバーとタスクバーに、Dead Friendly とアイコンが出る
- [ ] 日本語と英語の文字が四角にならない
- [ ] 音（BGM と効果音）が出る。オプションで音量が変わる
- [ ] ステージを 1 つ遊べる。ボールの発射・当たり・資源の回収が動く
- [ ] スキルツリーで強化できる
- [ ] 一度終了して起動し直すと、セーブが残っている
- [ ] 左端のトリプルタップで、デバッグメニューが出ない
- [ ] Shift+Tab で Steam のオーバーレイが開く（Steam から起動したとき）
- [ ] 実績の条件を満たすと、オーバーレイに通知が出る（Steam から起動したとき）
- [ ] Steam を通さずに exe を起動すると、Steam から起動し直される（`steam_appid.txt` を置いていないとき）
- [ ] Alt+Enter でフルスクリーンとウィンドウが切り替わる

セーブは `%USERPROFILE%\AppData\LocalLow\SuzumeGames\Dead Friendly\` に、ログは同じフォルダの `Player.log` に出る。落ちたときは `Player.log` を見る。

## 6. Valve の確認に出す

Steamworks の「リリース前チェックリスト」で、ビルドの確認を申し込む。確認には数営業日かかる。確認を通ったあとは、ビルドを上げ直すたびに確認を受けなくてよい。
