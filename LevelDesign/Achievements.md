# Steam の実績

## しくみ
- `Assets/Script/Steam/SteamManager.cs`：起動時に自動で作られ、Steam につなぐ。毎フレーム `RunCallbacks` を呼び、終了時に切る。Steam が動いていなければ何もしない（ゲームはそのまま遊べる）。
- `Assets/Script/Steam/SteamAchievements.cs`：実績の一覧と条件。`SaveLoader` が読み込みのあとに `Bind` する。
  - 図鑑・ワクチン・マイルストーン・ステージクリアなどが変わったら印をつけ、1 秒に 1 回まとめて条件をたしかめる。
  - 条件はセーブから見るので、Steam につながっていなかったときの分も、次につながったときに解除される。
  - Steam に送れなかった実績や、保存（`StoreStats`）に失敗した実績は、次の間隔（1 秒後）にもう一度送る。
- ライブラリは Steamworks.NET 2025.165.0（`Packages/manifest.json`）。Windows / macOS / Linux のビルドだけで動く。
- AppID はプロジェクト直下の `steam_appid.txt`。今は試し用の 480（Spacewar）。

## 残っている作業（2026-11-21 時点）
コードはコンパイルが通ることまで確かめた。Steam で実際に解除されるかは、まだ確かめていない（AppID が 480 のあいだは、Steam 側がすべて「未登録」になるため）。

- [ ] 本番の AppID を設定する（下の「本番の AppID が決まったら」の 1・2）
- [ ] Steamworks に 19 個の実績を登録して公開する（アイコンも含む）
- [ ] **Steam で実績を確認する**：Steam を起動してエディタで遊び、次を確かめる
  - [ ] コンソールに `[Steam] つながりました。` と出る
  - [ ] デバッグメニューの「Steamの実績をログに出す」で、登録した実績がすべて「未登録」ではなくなっている
  - [ ] 条件を満たした実績が解除され、Steam のオーバーレイに通知が出る
  - [ ] Steam を切った状態でスキルを覚え、Steam をつないで起動し直すと `ACH_SKILL_FIRST` が解除される（セーブから判定できているか）
  - [ ] 「Steamの実績をすべて消す」のあと、条件を満たしている実績がまた解除される
  - [ ] Steam を通さず起動したビルドで、Steam から起動し直される（`ReleaseAppId` を入れたあと）
- [ ] ブロックの数（1,000 / 100,000）を、遊んだ感触に合わせて決める

## 本番の AppID が決まったら
1. `steam_appid.txt` を本番の AppID にする。
2. `SteamManager.ReleaseAppId` を本番の AppID にする（Steam を通さずに起動されたとき、Steam から起動し直す）。
3. Steamworks の「統計と実績」で、下の表の API 名どおりに実績を登録して公開する。
4. ビルドを Steam を通さずに試すときは、exe の横にも `steam_appid.txt` を置く（Steam に上げるビルドには入れない）。

## 実績の一覧
API 名は変えない。足すときは `SteamAchievements.defs` の末尾に足し、Steamworks にも同じ名前で登録する。

| API 名 | 条件 | 名前（日本語） | 説明（日本語） | Name (EN) | Description (EN) | 隠す |
|---|---|---|---|---|---|---|
| ACH_FIRST_RUN | 1 回遊ぶ | はじめての出勤 | 1 回遊んだ。おつかれさま。 | First Shift | Finish your first run. Nice work. | |
| ACH_FIRST_CLEAR | ステージを 1 つクリア | ひとまず片づいた | ステージを初めてクリアした。 | Tidied Up, Sort Of | Clear a stage for the first time. | |
| ACH_STAGE_5 | ステージ 5 までクリア | だいぶ慣れてきた | ステージ 5 までクリアした。 | Getting the Hang of It | Clear stage 5. | |
| ACH_STAGE_ALL | 全ステージ（13）をクリア | 町内ひとまわり | すべてのステージをクリアした。 | Around the Block | Clear every stage. | |
| ACH_BOSS_101 | 大ゾンビを倒す | 大きいのもいた | 大ゾンビを倒した。 | There Was a Big One | Defeat the Big Zombie. | ○ |
| ACH_BOSS_102 | 甲羅ボスを倒す | かたい殻のなか | 甲羅ボスを倒した。 | Inside the Shell | Defeat the Shell Boss. | ○ |
| ACH_BOSS_103 | 再生ボスを倒す | 治るより早く | 再生ボスを倒した。 | Faster Than It Heals | Defeat the Regen Boss. | ○ |
| ACH_DEFEAT_1000 | ブロックを合計 1,000 個壊す | 千の出会い | ブロックを合計 1,000 個壊した。 | A Thousand Meetings | Break 1,000 blocks in total. | |
| ACH_DEFEAT_100000 | ブロックを合計 100,000 個壊す | もう数えていない | ブロックを合計 100,000 個壊した。 | Stopped Counting | Break 100,000 blocks in total. | |
| ACH_SKILL_FIRST | スキルを 1 つ覚える | 手に職 | スキルを初めて覚えた。 | Learned a Trade | Learn your first skill. | |
| ACH_MILESTONE_FIRST | マイルストーンを 1 回受け取る | 記念日 | マイルストーンを初めて受け取った。 | An Anniversary | Claim your first milestone. | |
| ACH_BESTIARY_ALL | 図鑑の 24 項目（雑魚 11、ボス 13）をすべて発見 | ご近所さん全員 | 図鑑の項目をすべて発見した。 | Met the Whole Neighborhood | Discover every bestiary entry. | |
| ACH_RESEARCH_FIRST | 図鑑で 1 回研究する | 観察はじめ | 図鑑の研究を初めてした。 | Field Notes, Page One | Research a bestiary entry. | |
| ACH_RESEARCH_MAX | どれか 1 つを最大 Lv にする | くわしい人 | ひとつの項目を最大 Lv まで研究した。 | Local Expert | Max out research on one entry. | |
| ACH_RESEARCH_ALL | ボス以外すべてを最大 Lv にする | ゾンビ博士 | すべての項目を最大 Lv まで研究した。 | Doctor of Zombies | Max out research on every entry. | |
| ACH_VACCINE_LAB | ワクチン研究所を開く | 研究所、はじめました | ワクチン研究所を開いた。 | Lab Now Open | Open the Vaccine Lab. | |
| ACH_VACCINE_POUR | ワクチンに 1 回注ぐ | ひとしずく目 | ワクチンに初めて注いだ。 | The First Drop | Pour into the vaccine for the first time. | |
| ACH_VACCINE_FULL | ゲージを満タンにする | できちゃった | ワクチンが完成した。 | Well, It's Done | Complete the vaccine. | ○ |
| ACH_VACCINE_CLEAR | ワクチンを撒いてエンディングを見る | Dead Friendly | ワクチンを撒いた。みんな、ちょっと元気。 | Dead Friendly | Spread the vaccine. Everyone feels a bit better. | ○ |

- ACH_BOSS_101〜103 は、各タイプの基本の形（図鑑の id 101〜103。段 0・3・6 のボス）を倒したとき。図鑑のボスを形ごとに分けたあとも、id はそのまま。
- 名前と説明は Steamworks 側で設定する（ゲーム内の言語データ `SO_Locale` には入れない）。
- 「隠す」に ○ のものは、Steamworks で「隠し実績」にするのがおすすめ（ボスの名前とエンディングを先に見せない）。
- ブロックの数（1,000 / 100,000）は仮の値。遊んだ感触に合わせて変えてよい（変えるのは `SteamAchievements.defs` の数字だけ）。
- アイコンは Steamworks に 1 実績につき「解除後」「解除前」の 2 枚（64×64 の JPG）が要る。

## 試し方
- エディタで試すときは、Steam を起動しておく。つながると、コンソールに `[Steam] つながりました。` と出る。
- デバッグメニューの「実績」に 2 つある。
  - 「Steamの実績をログに出す」：実績ごとに、条件を満たしているか、Steam 側で解除済みかを出す。AppID が 480 のあいだは、Steam 側はすべて「未登録」になる。
  - 「Steamの実績をすべて消す」：Steam 側の実績を未解除に戻す。条件を満たしているものは、すぐにまた解除される。
- 「セーブを消す」（オプション）では、Steam 側の実績は消えない（Steam の実績は消さないのがふつう）。
