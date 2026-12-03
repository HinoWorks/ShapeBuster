# Steam ストアページの文章

ストアページに貼る文章の下書き。

英語は、母語話者に一度見てもらってから公開する。

## 短い説明（300 文字まで）

**英語**（281 文字）

```
A chill brick-breaker meets incremental game. Bounce balls into descending zombies, collect what they drop, and spend it on a sprawling skill tree. Lose, upgrade, go again. Fill a diary with odd zombie observations, and work toward a vaccine that might just make everyone friendly.
```

**日本語**（119 文字）

```
ゆるいブロック崩し×インクリメンタル。下りてくるゾンビにボールを跳ね返して当て、落とした素材で広いスキルツリーを育てる。負けても、強化して、もう一回。ちょっと変なゾンビの観察日記をつけながら、みんなを「いいやつ」にするワクチンを目指そう。
```

## このゲームについて

Steamworks の「このゲームについて」の欄にそのまま貼る。

### 英語

```
Everyone in town turned into zombies. But you still have a ball.

Aim, bounce, and break the zombies coming down.

Lose? Upgrade and go again.



Features

・Chill vibes: laid-back days and a bite-sized story

・Tough zombies: shelled, see-through, splitting

・Observation diary: with slightly odd notes

・A vaccine: waiting at the end
```

### 日本語

```
町のみんながゾンビになった。でもボールならある。

ねらって、跳ね返して、下りてくるゾンビを崩そう。

負けても強化してもう1回。



特徴

・チルな雰囲気 : のんびりした日々とコンパクトなストーリー

・手強いゾンビたち : 殻付き、透明化、分裂

・観察日記 : 少し変な記録付き

・ワクチン : 最後に待っているもの
```

## 書くときに守ったこと

- 資源のコードネーム（AA〜FF）は出さず、「素材」と書く。
- エンディングの中身（ゾンビのままで、噛まなくなって友だちになる）は書かない。短い説明の "make everyone friendly" と、タイトルの「Dead Friendly」で匂わせるだけにする。
- オートプレイはエディタ専用のテスト機能でビルドに入らないので、「放置」をうたわない。

## キービジュアルの素材

**Tools → ストア素材 → キービジュアルの素材を書き出す**（`Assets/Editor/KeyVisualExport.cs`）で、ゾンビ・ボス・ボールを背景を透かした PNG で `StoreArt/KeyVisual/` に書き出す。見た目を変えたら、もう一度実行する。

| フォルダ | 中身 | 大きさ |
|---|---|---|
| `zombies/` | 雑魚（通常・縦長・横長・装甲・再生・膨張・分裂・幽霊）とガラス・宝箱・石。顔は種を変えて、通常は 8 枚、ほかは 3 枚 | 1 マス 360px（余白込みで 403px） |
| `bosses/` | ボス 15 体。顔違いを 2 枚ずつ | 同じく 1 マス 360px |
| `balls/` | ボール 9 種類 | 1024×1024 |
| `_contact_sheet.png` | 全部を一覧にした確認用の画像 | |

- 1 マスを 360px（ドットの細かさ 6・8・9・12 のどれでも割り切れる数）で撮るので、ドットの幅がそろい、にじまない。拡大するときもニアレストネイバーで整数倍にする。
- キービジュアルは案 A（上にゾンビが 3〜5 体、真ん中に光るボールと跳ね返りの軌跡、下にロゴ）で作る。
- ラフは `StoreArt/Rough/`（メイン 1232×706・ヘッダー 920×430・小 462×174）。`python3 StoreArt/Rough/rough.py StoreArt/KeyVisual Assets/Font/Thaleah_PixelFont/Materials/ThaleahFat_TTF.ttf StoreArt/Rough StoreArt/StageBackground/stage00_residential_after.png` で作り直せる（最後の引数が背景。外すと夕暮れのグラデーション）。背景は住宅地のワクチンを撒いた後で、ゾンビとボールはフィールド（床）の中に収める。ロゴは仮で、ThaleahFat で「DEAD FRIENDLY」と打っただけ。
- ステージ背景は `StoreArt/StageBackground/`（3840×2160）。景色の 7 か所（住宅地・公園・小さな駅・商店街・川べり・神社と墓地・研究所のそば）を、ワクチンを撒く前（before）と後（after）で撮った。プレイモードで `BlockSession.BuildArena` を呼び、ブロック・ボール・デッドライン・照準・UI を消してメインカメラで撮ったもの（2026-11-27）。メニューの書き出しツールはまだない。
- 2026-12-01 に床の色と外側の景色（明るさと地面の色）を変えたので、ステージ背景 14 枚と、それを使ったラフは、今のゲームと色が違う。撮り直しはしない（そのまま使う）。
- 後の段ほど列が増えてフィールドが広がるので、左右の景色の帯は細くなる（研究所のそばはほとんど見えない）。
