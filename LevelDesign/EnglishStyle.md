# 英語の書き方の決まり

Locale シートの `en` の列を書くときの決まり。日本語の書き方の決まりは `Bestiary.md` の 5 章にある。
英語の文言は Claude が担当する。新しい文言を足すときも、直すときも、この決まりにそろえる。

## 1. 全体

- **アメリカ英語**で書く（color・gray・Mom）。
- 数の書き方は英語の形（1,234.5）。コードで地域設定によらずこの形にしている（`StaticManager.UseInvariantCulture`）。
- 全角のスペース（　）や全角の記号は使わない。並べるためのすき間は半角スペース 2 つにする。表のように並べる文（`forgotten.7.text` のタイムカード）だけは例外。
- 改行の前にスペースを残さない（中央そろえの文がずれる）。
- 引用符はまっすぐなもの（"）を使う。ダッシュは「—」。
- `{0}`・`[A]`・`<size>` などのタグは、日本語と同じ数だけ、壊さずに残す。

## 2. 語り口（日記・図鑑・わすれもの・ワクチン・結末）

- 語り手は町に一人残った子ども。英語では一人称の **I** を使う（日本語は一人称を使わないが、英語で主語を抜くと電報のように硬くなるため）。結末の文も同じ。
- 短い文と、やさしい言葉で書く。むずかしい言葉や大人の言い回し（"therefore"・"perhaps" など）は使わない。
- 縮約形（it's・don't・I'll）を使う。子どもの声になり、やわらかく聞こえる。
- とぼけた所や、ゾンビへのやさしさは、そのまま残す。説明しすぎない。日本語で書いていないことは足さない。
- 日本の生活のもので、英語の人に分からないものは、少しだけ言葉を足す（例：ポチは "Pochi, the dog across the street"）。
- 大人の文（所長の日誌・ポスター・新聞）は、大人の書き方にする。

## 3. UI とスキル

- ボタン・見出しは、単語の頭を大文字にする（Title Case）。`Stage Select`・`Time Left`。
- 説明の文は、ふつうの文の書き方（文の頭だけ大文字）で、終わりにピリオドを付ける。
- 数の値が入るスキルの説明は「**項目 [A].**」の形にする。`[A]` には「+10.0 %」のように符号付きの値が入るので、"increases by" と重ねない。
  - 例：`Ball damage [A].` → 「Ball damage +10.0 %.」
- 決まった割合など、値が `[A]` に入らない説明は、ふつうの文で書く（`On hit, 10% chance to burn its whole column.`）。
- ゲーマー向けの言葉（proc・DPS など）は使わない。"chance" を使う。

## 4. 用語集

一度決めた呼び方は変えない。新しい言葉を足したら、ここにも足す。

### 画面とモード

| 日本語 | 英語 | メモ |
|---|---|---|
| スキルツリー | Skill Tree | |
| マイルストーン | Milestones | タブの名前は複数形 |
| 変換 | Convert（タブ）／ Conversion（名詞） | 「変換速度」は Conversion Speed |
| ゾンビ図鑑 | Zombie Log | |
| にっき | Diary | |
| ワクチン | Vaccine | |
| わすれもの | Left Behind（タブ）／ things left behind（文の中） | |
| 復讐のツリー・裏のスキル | Revenge Tree | |
| アジト | hideout | |
| 段・ステージ | Stage | |
| エンドレス | Endless | |
| ラン（1 回のプレイ） | run | 「セッション」は使わない |

### インゲーム

| 日本語 | 英語 | メモ |
|---|---|---|
| ゾンビ（ブロック） | zombie | 日本語のスキルの説明は「ブロック」と書いている所があるが、英語は全部 zombie にする |
| ボス | boss | |
| 発射する | launch | 「撃つ」も launch。タレットとビームだけ fire・shoot |
| 発射エリア | launch area | |
| 攻撃力 | damage | "attack" は使わない |
| クリティカル率／倍率 | Critical Chance ／ Critical Damage | |
| 球速 | Ball Speed | |
| 発生率 | chance | |
| 拾う・回収 | pick up ／ catch（キャッチのスキル） | |
| 加速帯 | boost strip | |
| パワーアップエリア | Power Zone | |
| デッドライン | the bottom line | 英語の deadline は「締め切り」なので使わない |
| 列／段（ブロックの並び） | column ／ row | |

### ボール

| 日本語 | 英語 |
|---|---|
| ノーマル | Normal Ball |
| ボム | Bomb Ball |
| レーザー（縦） | Laser Ball（効果は column laser） |
| 横レーザー | Row Laser Ball |
| クロス | Cross Ball |
| ポイズン | Poison Ball（沼は poison pool） |
| ヘビー | Heavy Ball |
| オービット | Orbit Ball（回る玉は satellite） |
| タレット | Turret |
| オートビーム | Auto Beam |

### 資源

画面に出す名前は、単語の頭を大文字にする。文の中でも同じ（"Zombie Cells dropped +10.0 %."）。コードネーム（AA〜FF・A〜D）は文に出さない。

| コード | 日本語 | 英語（1 つ ／ 複数） |
|---|---|---|
| AA | ゾンビの細胞 | Zombie Cell ／ Zombie Cells |
| BB | 再生の種 | Regen Seed ／ Regen Seeds |
| CC | 装甲のかけら | Armor Shard ／ Armor Shards |
| DD | 抽出液 | Extract |
| EE | ふわふわしたもの | Wisp ／ Wisps |
| FF | ボスの核 | Boss Core ／ Boss Cores |
| — | にくしみ | Hatred |

### ゾンビの種類

| 日本語 | 英語 |
|---|---|
| ゾンビ（通常） | Zombie ／ regular zombie |
| 装甲ゾンビ | Armored Zombie |
| 再生ゾンビ | Regen Zombie |
| 膨張ゾンビ | Bloated Zombie |
| 分裂ゾンビ | Splitting Zombie |
| 幽霊ゾンビ | Ghost Zombie |
| せっかちゾンビ | Hasty Zombie |
| くるりゾンビ | Twirling Zombie |
| ガラス・宝箱・石 | Glass ／ Treasure Chest ／ Stone |

### 物語

| 日本語 | 英語 | メモ |
|---|---|---|
| お母さん | Mom | |
| 所長 | the Director | |
| あの大人たち | those grown-ups | |
| あの声 | that voice | |
| キャッチボール | play catch | |
| こんど（しよう） | next time | 箱の手紙とわすれもの 4 のコメントでつながる言葉なので、2 か所とも "next time" にそろえる（結末の最後の一文は 2026-12-22 に「もうだれもきずつかない。」に変えた） |
| 思い出す／思い出さない | Remember ／ Don't Remember | |
| 選んだ日に戻る | Back to That Day | |

## 5. 直し方の流れ

1. Locale シートの `en` の列を直す（正本はシート）。直す行だけを `GssPaste/Locale_<名前>.tsv` に置き、`GssPaste/README.md` に貼る場所を書く。TSV には「今の英語」と「変えた理由（日本語）」の列も付けて、日本語だけで確かめられるようにする。
2. 貼って読み込んだら、英語にしてボタンや欄から文字がはみ出していないかを見る。
