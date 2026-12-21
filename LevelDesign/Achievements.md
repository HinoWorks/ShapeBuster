# Steam の実績

## しくみ
- `Assets/Script/Steam/SteamManager.cs`：起動時に自動で作られ、Steam につなぐ。毎フレーム `RunCallbacks` を呼び、終了時に切る。Steam が動いていなければ何もしない（ゲームはそのまま遊べる）。
- `Assets/Script/Steam/SteamAchievements.cs`：実績の一覧と条件。`SaveLoader` が読み込みのあとに `Bind` する。
  - 図鑑・ワクチン・マイルストーン・ステージクリアなどが変わったら印をつけ、1 秒に 1 回まとめて条件をたしかめる。
  - 条件はセーブから見るので、Steam につながっていなかったときの分も、次につながったときに解除される。
  - Steam に送れなかった実績や、保存（`StoreStats`）に失敗した実績は、次の間隔（1 秒後）にもう一度送る。
- ライブラリは Steamworks.NET 2025.165.0（`Packages/manifest.json`）。Windows / macOS / Linux のビルドだけで動く。
- AppID は 5732400（Dead Friendly）。プロジェクト直下の `steam_appid.txt` と `SteamManager.ReleaseAppId` の 2 か所にある。

## 残っている作業（2026-12-05 時点）
2026-12-05 に、エディタから Steam につないで確かめた。Steam から 20 個すべてが見え、セーブで条件を満たしていた 16 個がまとめて解除された。隠す設定も 4 個に入っている。

- [x] 本番の AppID を設定する（5732400。2026-12-05）
- [x] Steamworks に 20 個の実績を登録して公開する（アイコンと隠し設定も含む）
- [x] 結末の実績 2 個（ACH_TRUE_END・ACH_BAD_END）を足し、ACH_FORGOTTEN_ALL を「わすれものなし」に付け直して、アイコンも差し替えて公開する（2026-12-21。これで 22 個。隠し実績は 6 個）
- [ ] 22 個すべてが Steam から見えるか（デバッグメニューの「Steamの実績をログに出す」で「未登録」がないか）確かめる
- メモ：Unity を開いたまま Steam を起動し直すと、つながらなくなる（`ConnectToGlobalUser failed`）。そのときは Unity を開き直す。
- [ ] **Steam で実績を確認する**：Steam を起動してエディタで遊び、次を確かめる
  - [x] コンソールに `[Steam] つながりました。` と出る
  - [x] デバッグメニューの「Steamの実績をログに出す」で、登録した実績がすべて「未登録」ではなくなっている
  - [ ] 条件を満たした実績が解除され、Steam のオーバーレイに通知が出る
  - [x] Steam につながっていないあいだに条件を満たした実績が、つないだときに解除される（16 個がまとめて解除された）
  - [ ] 「Steamの実績をすべて消す」のあと、条件を満たしている実績がまた解除される
  - [ ] Steam を通さず起動したビルドで、Steam から起動し直される（`ReleaseAppId` を入れたあと）

## 本番の AppID が決まったら
1. `steam_appid.txt` を本番の AppID にする。
2. `SteamManager.ReleaseAppId` を本番の AppID にする（Steam を通さずに起動されたとき、Steam から起動し直す）。
3. Steamworks の「統計と実績」で、下の表の API 名どおりに実績を登録して公開する。
4. ビルドを Steam を通さずに試すときは、exe の横にも `steam_appid.txt` を置く（Steam に上げるビルドには入れない）。

## 実績の一覧
API 名は変えない。足すときは `SteamAchievements.defs` の末尾に足し、Steamworks にも同じ名前で登録する。

| API 名 | 条件 | 名前（日本語） | 説明（日本語） | Name (EN) | Description (EN) | 隠す |
|---|---|---|---|---|---|---|
| ACH_FIRST_RUN | 1 回遊ぶ | はんぶんの世界 | はじめて 1 回遊んだ。 | Half a World | Finish your first run. | |
| ACH_FIRST_CLEAR | ステージを 1 つクリア | 道があいた | ステージをはじめてクリアした。 | The Road's Clear | Clear a stage for the first time. | |
| ACH_STAGE_5 | ステージ 5 をクリア（6 段目） | だいぶ慣れてきた | ステージ 5 までクリアした。 | Getting the Hang of It | Clear stage 5. | |
| ACH_STAGE_ALL | 全ステージ（13）をクリア | 町内ひとまわり | すべてのステージをクリアした。 | Around the Block | Clear every stage. | |
| ACH_DEFEAT_1000 | ブロックを合計 1,000 個壊す | 千回のこんにちは | ゾンビを合計 1,000 体倒した。 | A Thousand Hellos | Defeat 1,000 zombies in total. | |
| ACH_DEFEAT_10000 | ブロックを合計 10,000 個壊す | もう数えていない | ゾンビを合計 10,000 体倒した。 | Stopped Counting | Defeat 10,000 zombies in total. | |
| ACH_SKILL_FIRST | スキルを 1 つ覚える | ひとつおぼえた | スキルをはじめて覚えた。 | Learned One Thing | Learn your first skill. | |
| ACH_MILESTONE_FIRST | マイルストーンを 1 回受け取る | きょうはいい日 | マイルストーンをはじめて受け取った。 | A Good Day | Claim your first milestone. | |
| ACH_BESTIARY_ALL | 図鑑の 24 項目（雑魚 11、ボス 13）をすべて発見 | ご近所さん全員 | ゾンビ図鑑の項目をすべて見つけた。 | Met the Whole Neighborhood | Discover every entry in the Zombie Log. | |
| ACH_RESEARCH_FIRST | 図鑑で 1 回研究する | 観察はじめ | ゾンビ図鑑ではじめて研究した。 | Field Notes, Page One | Research an entry in the Zombie Log. | |
| ACH_RESEARCH_MAX | どれか 1 つを最大 Lv にする | ちょっとくわしい | ゾンビ図鑑の項目をひとつ研究完了にした。 | Kind of an Expert | Complete research on one Zombie Log entry. | |
| ACH_RESEARCH_ALL | ボス以外すべてを最大 Lv にする | ゾンビ博士 | 研究できる項目をすべて研究完了にした。 | Doctor of Zombies | Complete research on every Zombie Log entry. | |
| ACH_VACCINE_LAB | ワクチン研究所を開く | おじゃまします | ワクチン研究所を開いた。 | Pardon the Intrusion | Unlock the Vaccine Lab. | |
| ACH_VACCINE_POUR | ワクチンに 1 回注ぐ | ひとしずく目 | ワクチンにはじめて注いだ。 | The First Drop | Pour into the vaccine for the first time. | |
| ACH_VACCINE_FULL | ゲージを満タンにする | できあがり | ワクチンが完成した。 | All Done | Complete the vaccine. | ○ |
| ACH_VACCINE_CLEAR | ワクチンを撒いてエンディングを見る | Dead Friendly | ワクチンを撒いた。みんなちょっと元気。 | Dead Friendly | Spread the vaccine. Everyone feels a bit better. | ○ |
| ACH_ENDLESS_FIRST | エンドレスモードを 1 回遊ぶ | まだ終わらない | エンドレスをはじめて遊んだ。 | Not Over Yet | Play Endless. | |
| ACH_ENDLESS_TIME | エンドレスモードで 2 分（120 秒）生き残る | おかわり自由 | エンドレスで 2 分生き残った。 | Free Refills | Survive 2 minutes in Endless. | |
| ACH_FORGOTTEN_FIRST | わすれものを 1 つ見つける | だれかのわすれもの | わすれものをはじめて見つけた。 | Someone Left This | Find something left behind. | ○ |
| ACH_FORGOTTEN_ALL | わすれものを全部（12 個）見つける | わすれものなし（2026-12-19 に「おねがいどおり」から変更） | わすれものをすべて見つけた。 | Nothing Left Behind | Find everything left behind. | ○ |
| ACH_TRUE_END | 9990「思い出さない」を選び、トゥルーエンドを見る（`EndingRuntime.TrueSeen`。「選んだ日に戻る」でも消えない） | おねがいどおり | 思い出さないことにした。 | As Wished | Chose not to remember. | ○ |
| ACH_BAD_END | 9991「思い出す」を選び、段 14 を攻略してバッドエンドを見る（`EndingRuntime.BadSeen`。「選んだ日に戻る」でも消えない） | あの大人たちと同じ | きらいだった大人に、なった。 | Just Like Them | Became the grown-up you hated. | ○ |

- **結末の実績**（2026-12-19 に決定。`TrueStory.md` の 11 章）
  - 「おねがいどおり」（As Wished）は、わすれもの全部からトゥルーエンドへ移す。だれもきずつけない世界で、お母さんとの約束を果たす結末なので、昔の自分のおねがいがそのままかなった形になる。ACH_FORGOTTEN_ALL は Steamworks に登録済みなので API 名は残し、名前と説明だけ Steamworks で付け直す。アイコン（色がそろった丸い世界）も ACH_TRUE_END へ移す（2026-12-21 に Steamworks へ反映済み）。
  - バッドエンドの「あの大人たちと同じ」は、自分が嫌いだった姿（物 9 の「にこにこしながら人をきずつける」大人）に自分がなったことを、ストレートに言う。下の「名前の調子」（やわらかい・とぼけた）と「説明の書き方」（条件の 1 文だけ・読点を打たない）からは、わざと外す。ここだけ調子が変わること自体が、結末の重さになる。
  - ACH_FORGOTTEN_ALL は「わすれものなし」（Nothing Left Behind）に付け直して残す。学校の「わすれものはありませんか」の言い方で、全部見つけたお祝いに読める。本当は、全部見つけたのにまだ思い出していない。すぐあとに「思い出す／思い出さない」の選択が来るので、選ぶ前の区切りになる。
  - 2 つとも、Steamworks に隠し実績として登録した（2026-12-21）。

- ボスを倒した実績（ACH_BOSS_101〜103）は、ステージクリアの実績と同じタイミングで取れるため外した（2026-12-04）。まだ Steamworks に登録していないので、API 名を消しても問題ない。
- ステージの番号は画面と同じく 0 から数える。ACH_STAGE_5 は「ステージ 5 をクリアした（6 段クリア）」とき。
- **名前で世界観を匂わせる実績**（2026-12-04 に決定）：真相の見せ方（`TrueStory.md` の 3 章）と同じく、取った時点では意味がわからず、わすれものを読んだあとに意味が変わる名前にする。説明はのんきなままにして、名前との温度差で違和感を出す。チルな前半とのギャップを薄めないよう、次の 3 つだけにする。
  - ACH_FIRST_RUN「はんぶんの世界」：主人公の薬は「死んだ人がもどる」と「人をきずつけない」の半分しか効かなかった。最初の 1 回は、その半分だけ叶った世界から始まる。
  - ACH_VACCINE_CLEAR「Dead Friendly」：タイトルそのものが薬の 2 つの半分になっている。Dead は「死んだ人がもどる」（爆発で効いた半分＝はんぶんの世界）、Friendly は「人をきずつけない」（ワクチンで補う半分）。ここで世界がそろう。
  - 「おねがいどおり」（As Wished）：真相を知ると、町がこうなったのは昔の自分のおねがいどおりだった、と読める（`TrueStory.md` の、声に従った結果、世界は昔の自分が望んだ形になった、とにっき 11 のおねがい）。2026-12-19 に、わすれもの全部（ACH_FORGOTTEN_ALL）からトゥルーエンド（ACH_TRUE_END）へ移した。
  - 3 つを取る順（はじまり → エンディング → トゥルーエンド）に並べると、1 本の話になる。
- **名前の調子**（2026-12-04 に見直した）：名前は、町に一人残った子どもが日記に書きそうな、やわらかくて少しとぼけた言葉にする。大人の慣用句（手に職など）や、お店の貼り紙のもじり（〜はじめました）は使わない。ほかの意味にとれる言葉（できちゃった）も避ける。ゾンビはご近所さんなので、「片づける」のような冷たい言い方もしない。
  - ACH_VACCINE_LAB「おじゃまします」は、研究所が実は主人公の働いていた場所なので、真相を知ると少しだけ読み変わる。目立つ 3 つ（上）の邪魔にならない、ごく小さな読み変わりにとどめる。
  - ACH_ENDLESS_TIME「おかわり自由」は大人の言葉だが、エンドレスのとぼけた冗談として残した。
- **説明の書き方**（2026-12-04 に決めた）：説明は、何をすれば取れるかがわかる条件の 1 文だけにする。名前でとぼけて、説明は平らにすることで、名前との温度差を出す。
  - 呼び方はゲーム内にそろえる（ゾンビ図鑑／Zombie Log、エンドレス／Endless、研究完了、わすれもの／Left Behind）。「初めて」はひらがなの「はじめて」にし、短い文に読点を打たない。
  - 2 文目（日記のひとこと）は ACH_VACCINE_CLEAR の「みんなちょっと元気。」だけにする。エンディングのしめで、名前が日本語でも英語の「Dead Friendly」なので、日本語のことばの手ざわりはこの一言だけになる。死んでいる（Dead）のに元気、で Friendly の半分がそろった世界を表す。ほかに 2 文目を足すと、この一言が目立たなくなる。
- 名前と説明は Steamworks 側で設定する（ゲーム内の言語データ `SO_Locale` には入れない）。
- 「隠す」に ○ のものは、Steamworks で「隠し実績」にするのがおすすめ（エンディングと、クリア後のわすれものを先に見せない）。
- エンドレスの実績は、セーブの自己ベスト（`SaveLoader.EndlessBestTime`）で判定する。0 より大きければ 1 回遊んだことになる。目標の秒数は `SteamAchievements.EndlessTimeGoal`（120 秒）。自己ベストは全クリアのセーブで 31 秒、クリア後に少し遊んだセーブで 111 秒だったので、クリア後に少し強くすれば届く 2 分にした（2026-12-04）。HP が 10 秒ごとに 1.2 倍になるため、3 分は 111 秒の 3.6 倍ほどのダメージが要り、現実的でない。
- わすれものの実績は、見つけた数（`ForgottenRuntime.FoundCount`）で判定する。1 つ目は値段が 0 なので、奥のかぎ（9007）を取った時点で見つかる。
- ブロックの数は、全クリアまで遊んだセーブ（約 140 分）の数から決めた（2026-12-04）。
  - そのセーブでは、ステージ 8 までで 3,282 個、全クリアで 7,533 個。クリア後に少し遊んだ今のセーブで 8,434 個。
  - 1,000 個は序盤（20 分ほど）に取れる。10,000 個はクリア後のやりこみ（エンドレスやわすれもの集め）で取れる。
  - 前の 100,000 個は、クリアの 13 倍ほどで、30 時間近くかかるため下げた。API 名も `ACH_DEFEAT_10000` に変えた。
- アイコンは Steamworks に 1 実績につき「解除後」「解除前」の 2 枚（64×64 の JPG）が要る。
  - `python3 IconGen/achievement_icons.py` で作る（2026-12-04。試作）。32×32 のドット絵を 2 倍にして暗い地に置き、`StoreArt/Achievements/<API 名>.jpg`（解除後）と `<API 名>_locked.jpg`（解除前。灰色で暗い）に書き出す。一覧は `IconGen/_preview_achievement.png`。
  - 絵は、スキル・マイルストーン・わすれもののアイコンを流用したものと、新しく描いたもの（はんぶんの世界の丸い世界、おじゃましますのドア、Dead Friendly のゾンビとハート、おねがいどおりの、色がそろって点線のつなぎ目が残る丸い世界（はんぶんの世界と対）など）がある。何を描いたかは、スクリプトの関数ごとの説明に書いた。
  - 結末の実績のアイコン（2026-12-21）：
    - ACH_TRUE_END（おねがいどおり）：色のそろった丸い世界を、ACH_FORGOTTEN_ALL から移した。
    - ACH_FORGOTTEN_ALL（わすれものなし）：学校の「わすれものはありませんか」の確かめる紙。3 つの欄に、全部緑のチェック。
    - ACH_BAD_END（あの大人たちと同じ）：段 14 の大人たちの顔（黒い体、暗い赤の枠、閉じた笑い目と大きな口）を、バッドエンドに入るときのひびが割る。色は `BlockPiece` の `AdultBlack` などに合わせる。
  - 余白：絵（輪郭まで）は、地のふち（1 ドット）から 2 ドット空けた 26×26 ドットの枠の真ん中に置く（統一感のため）。収まらない絵があると、書き出すときに警告が出るので、描き方を直す。道しるべ・観察ノート・フラスコは、元のアイコンが大きいので、この枠に収まるよう描き直してある。
  - ゾンビの絵（`game_zombie`）はゲーム中のゾンビに合わせる。地はドットごとに明るさを少しずらし、腐敗は黄緑に寄った暗いまだらのかたまり、そのところどころに赤い傷のドットを置く。地・腐敗・縁・目の色はゲーム画面のスクショから測った色で、マテリアルの値をそのまま使うと暗くなる（リニアの色空間のため）。アイコンは小さいので、口のまわりには腐敗を置かない。

## 試し方
- エディタで試すときは、Steam を起動しておく。つながると、コンソールに `[Steam] つながりました。` と出る。
- デバッグメニューの「実績」に 2 つある。
  - 「Steamの実績をログに出す」：実績ごとに、条件を満たしているか、Steam 側で解除済みかを出す。Steamworks で公開していない実績は、Steam 側で「未登録」になる。
  - 「Steamの実績をすべて消す」：Steam 側の実績を未解除に戻す。条件を満たしているものは、すぐにまた解除される。
- 「セーブを消す」（オプション）では、Steam 側の実績は消えない（Steam の実績は消さないのがふつう）。
