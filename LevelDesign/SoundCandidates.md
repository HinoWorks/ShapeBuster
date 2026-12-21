# 音の候補（BGM・効果音）

チルな雰囲気に合う、商用で使えるフリー音源の候補。2026-11-20 に Web で調べた結果で、音そのものはまだ聴いていない（印象はタイトル・説明・タグから判断）。確かめられなかった点は「未確認」と書いた。

## 1. 方針

- **BGM**：しゃろう（OpenTracks、旧 DOVA-SYNDROME）の曲でそろえる。作者が同じなので音色がそろい、ループ用のトラックがあり、クレジットもいらない。
- **効果音の土台**：Kenney のパック（CC0、クレジット不要）。UI と、何百回も鳴る音をこれでそろえる。
- **ごほうびの音**：Freesound の Qvantor のパック（CC0、クレジット不要）。マリンバやベルの柔らかい音が多い。
- **足りない音**：効果音ラボと Pixabay（どちらもクレジット不要）で補う。回復、毒、柔らかい爆発など。
- **何度も鳴る音**：ヒット、資源の回収、壁で跳ねる音は、1〜3 個をピッチ ±5〜10% のランダムで鳴らすと、聞き疲れしにくい。0.3 秒より長いものは切って使う。
- **使わないサイト**：OtoLogic と Zapsplat は、クレジット表記が必要なうえ、規約ページを取得できなかったので外した。

## 2. BGM（`BGMType`）

| BGM | 第一候補 | ほかの候補 |
|---|---|---|
| Title | **10℃**／しゃろう<br>https://opentracks.com/bgm/detail/12420<br>Lo-fi エレクトロニカ。遅く静かで、ピアノとアコギ | You and Me／しゃろう<br>https://opentracks.com/bgm/detail/13787<br><br>lofi Compilation／TAD（CC0）<br>https://opengameart.org/content/lofi-compilation |
| OutGame | **ローファイ少女は今日も寝不足**／しゃろう<br>https://opentracks.com/bgm/detail/11912<br>ピアノの Lo-fi hip hop。作業用の曲 | Chill lofi inspired／omfgdude（CC0）<br>https://opengameart.org/content/chill-lofi-inspired |
| InGame | **2:23 AM**／しゃろう<br>https://opentracks.com/bgm/detail/13494<br>エレキのリフが入った Lo-fi。テンポは普通 | Lofi Hip Hop Loop／omfgdude（CC0）<br>https://opengameart.org/node/94031<br><br>Chill (Loopable)／Pro Sensory（CC0、作者がクレジットを希望）<br>https://opengameart.org/content/chill-loopable |
| Boss | **さみしいおばけと東京の月**／しゃろう<br>https://opentracks.com/bgm/detail/14308<br>チルで少し不思議。緊張感は控えめ | Dark Forces (Loop)／Pro Sensory（CC0、作者がクレジットを希望）<br>https://opengameart.org/node/155953<br>緊張感ははっきりしているが、チルからは少し離れる |
| Result | **ヒダマリトロニカ**／しゃろう<br>https://opentracks.com/bgm/detail/8812<br>明るく優しい曲 | New Place of Work／brightwaltz<br>https://opentracks.com/bgm/detail/2175<br>30 秒の落ち着いたピアノ曲<br><br>Kenney Music Jingles（CC0）<br>https://kenney.nl/assets/music-jingles |

- **ループ用のトラック**：OpenTracks の曲は「トラック 2」がループ用。ヒダマリトロニカは、トラック 2 のあとにトラック 3 をつなぐとループする。
- **Pixabay の曲を使わない理由**：lofi は AI 生成の曲や Content ID に登録された曲が多い。実況動画に権利の申し立てが付くおそれがあるので、メインには使わない。

## 3. 効果音（`SEType`）

Kenney のパック：
- [Interface Sounds](https://kenney.nl/assets/interface-sounds)
- [UI Audio](https://kenney.nl/assets/ui-audio)
- [Impact Sounds](https://kenney.nl/assets/impact-sounds)
- [Digital Audio](https://kenney.nl/assets/digital-audio)
- [Sci-fi Sounds](https://kenney.nl/assets/sci-fi-sounds)

ファイル名はミラーで調べたもので、本家の zip では表記が少し違うかもしれない（未確認）。

Qvantor のパック：
- [UI](https://freesound.org/people/Qvantor/packs/46659/)
- [成功・レベルアップ・報酬](https://freesound.org/people/Qvantor/packs/46677/)
- [風切り音](https://freesound.org/people/Qvantor/packs/46647/)

### UI

| 効果音 | 候補 1 | 候補 2 |
|---|---|---|
| UI_Click | Kenney Interface `click_001`〜`005`／`select_*` | Qvantor UI パックの「soft tap」「wooden click」 |
| UI_Hover | Kenney UI Audio `rollover1`〜`6` | Qvantor「UI Hover Micro Swish」<br>https://freesound.org/people/Qvantor/sounds/878248/ |
| UI_Cancel | Kenney Interface `back_*`／`close_*` | Qvantor「UI Pop-up Close」<br>https://freesound.org/people/Qvantor/sounds/878252/ |
| UI_Purchase | Kenney Interface `confirmation_*` | Qvantor「Purchase Ka-Ching」<br>https://freesound.org/people/Qvantor/sounds/878619/ |
| UI_PurchaseMax | Qvantor「Rare Item Found」<br>https://freesound.org/people/Qvantor/sounds/878617/ | Qvantor 報酬パックの「achievement unlocked」 |
| UI_PopupOpen | Qvantor「UI Modal Open Chime」<br>https://freesound.org/people/Qvantor/sounds/878249/ | Kenney Interface `open_*` |
| UI_Error | Kenney Interface `error_*`（鋭くないもの） | 効果音ラボ「選択不可項目を押した時のエラー音」<br>https://soundeffect-lab.info/sound/button/ |

### インゲーム

| 効果音 | 候補 1 | 候補 2 |
|---|---|---|
| BallLaunch | Qvantor「Swish Swipe Short」<br>https://freesound.org/people/Qvantor/sounds/877976/ | Kenney Interface `pluck_001`・`002` |
| BlockHit（一番よく鳴る） | Kenney Impact `impact_soft_medium_*`／`impact_wood_light_*` | Pixabay「Marimba Bloop 1」（頭だけ切る）<br>https://pixabay.com/sound-effects/film-special-effects-marimba-bloop-1-188150/ |
| BlockHitCritical | Kenney Interface `glass_*`／`bong_001` | Kenney Impact `impact_bell_heavy_*`（音量は控えめに） |
| BlockBreak | Qvantor「UI Bubble Pop」<br>https://freesound.org/people/Qvantor/sounds/878245/ | Pixabay「Bubble Pop 06」（02〜08 もある）<br>https://pixabay.com/sound-effects/film-special-effects-bubble-pop-06-351337/ |
| ArmorDeflect | Kenney Impact `impact_plate_light_*`／`impact_metal_light_*` | 効果音ラボ「斬りつけるも弾き返される」<br>https://soundeffect-lab.info/sound/battle/ |
| RegenHeal | Qvantor「Heal Restore」<br>https://freesound.org/people/Qvantor/sounds/878621/ | 効果音ラボ「回復魔法1」<br>https://soundeffect-lab.info/sound/battle/ |
| Explosion | Pixabay「Soft Explosion Sound Effect」<br>https://pixabay.com/sound-effects/film-special-effects-soft-explosion-sound-effect-382043/ | Pixabay「Smoke Bomb」<br>https://pixabay.com/sound-effects/film-special-effects-smoke-bomb-6761/ |
| Laser | Kenney Sci-fi `laser_small_*` | Kenney Digital `laser_*`／`zap_*` |
| Poison | 効果音ラボ「毒魔法1」「毒魔法2」<br>https://soundeffect-lab.info/sound/battle/ | Kenney Sci-fi `slime` |
| ResourceCollect（一番よく鳴る） | Qvantor「Coin Collect」<br>https://freesound.org/people/Qvantor/sounds/878612/ | Kenney Digital `pep_sound_*`／Kenney Interface `tick_*` |
| BossSpawn | Qvantor の重低音パック（ライセンスは未確認）<br>https://freesound.org/people/Qvantor/packs/46705/ | 効果音ラボ「ジャジャーン」<br>https://soundeffect-lab.info/sound/anime/ |
| BossDefeat | Qvantor「Treasure Chest Reveal」<br>https://freesound.org/people/Qvantor/sounds/878615/ | Kenney Music Jingles `jingles_steel_*` |
| StageClear | Qvantor「Stage Clear」<br>https://freesound.org/people/Qvantor/sounds/878611/ | Kenney Music Jingles `jingles_pizzi_*` |
| StageFail | Pixabay「Marimba Game Over」<br>https://pixabay.com/sound-effects/film-special-effects-marimba-game-over-250960/ | Kenney Music Jingles の下がっていく曲（どれかは未確認） |

### これから足したい音（`SEType` にはまだない）

| 効果音 | 候補 1 | 候補 2 |
|---|---|---|
| 壁の加速帯 | Kenney Digital `phaser_up_*`／`zap_three_tone_up` | Kenney Interface `maximize_*` |
| 壁の減速帯 | Kenney Digital `phaser_down_*`／`zap_three_tone_down` | Pixabay「Power Down」<br>https://pixabay.com/sound-effects/film-special-effects-power-down-7103/ |
| ガラスが割れる | Kenney Impact `impact_glass_light_*` | 効果音ラボ「ガラスが割れる3 ワイングラス」 |
| 宝箱が開く | Qvantor「Treasure Chest Reveal」（BossDefeat と分けるなら別の音を選ぶ） | Qvantor「Jackpot Win」<br>https://freesound.org/people/Qvantor/sounds/878618/ |
| 壁で跳ねる | Kenney Interface `tick_*`（音量はかなり小さく） | Kenney UI Audio `click1`〜`5` |
| 甲羅が回る | Qvantor「Whoosh Swirl Spinning」<br>https://freesound.org/people/Qvantor/sounds/877983/ | Kenney Interface `scroll_*`／`switch_*` |
| 種が割れる | Kenney Impact `impact_wood_light_*`／`impact_plank_medium_*` | Pixabay「Crack walnuts」（1 回分だけ切る） |
| マイルストーンの受け取り | Qvantor「Item Get」<br>https://freesound.org/people/Qvantor/sounds/878616/ | Qvantor「Gem Sparkle」<br>https://freesound.org/people/Qvantor/sounds/878614/ |
| レベルアップ | Qvantor 報酬パックの「level up bells」 | 効果音ラボ「レベルアップ」<br>https://soundeffect-lab.info/sound/anime/ |

## 4. 利用規約の要点

| サイト | 商用 | クレジット | 気をつけること | 規約 |
|---|---|---|---|---|
| OpenTracks（旧 DOVA-SYNDROME） | 可（ゲームの BGM は例に挙がっている） | 不要 | 音源の配布、Content ID・JASRAC への登録、AI の学習は禁止。作曲者ごとの規約が優先される（上の候補はすべてサイトの規約どおり） | https://opentracks.com/help/articles/license/ |
| Kenney | 可 | 不要（CC0） | ロゴだけを使うのは禁止 | https://kenney.nl/support |
| Freesound | 音ごとに違う | CC0 なら不要 | 検索は CC0 に絞る。Qvantor のパックは CC0 と確認した（重低音パックだけ未確認） | https://freesound.org/help/faq/ |
| OpenGameArt | 曲ごとに違う | CC0 なら不要 | 必ず曲のページでライセンスを確かめる | 各ページ |
| 効果音ラボ | 可 | 不要 | アプリに組み込むのは再配布に当たらないと明記されている。Content ID への登録と AI の学習は禁止 | https://soundeffect-lab.info/agreement/ |
| Pixabay | 可 | 不要 | 単体での販売・配布は禁止。AI 生成の音や Content ID に登録された音に注意 | https://pixabay.com/service/license-summary/ |
| 魔王魂 | 可 | 任意 | 再配布と AI の学習は禁止 | https://maou.audio/rule/ |

## 5. 優しい効果音の候補（2026-11-25）

今のゲームの音（Kenney の `click_001`・`glass_002`/`006`・`impactWood_light_000` など、短くて柔らかい音）に近い、聞いて気持ちのいい音を集めた。どれも**商用で使えて、クレジット不要**のもの。

- **選び方**：サイトに書かれた名前と説明だけで選んだ。音はまだ聴いていない。使う前に必ず試聴する。
- **今、音が入っていない枠**を先に並べた（`SO_SoundData` で clips が空のもの：UI_Cancel・UI_PopupOpen・UI_Error・Poison・ResourceCollect・BossSpawn・BossDefeat・Transition）。
- **URL の書き方**：効果音ラボは一覧のページ、Pixabay は 1 音ずつのページ。Pixabay の URL は `https://pixabay.com` を省いて書いた。

### 5.1 今、音が入っていない枠

| 枠 | # | 音 | サイト | メモ |
|---|---|---|---|---|
| UI_Cancel | 1 | キャンセル5（チュン） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| | 2 | キャンセル6（ポップなイメージ） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| UI_PopupOpen | 3 | メニューを開く4（ウインドウが開く） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| | 4 | 説明ウインドウが開く | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| | 5 | Soft luxury air whoosh #8（1 秒） | Pixabay `/sound-effects/film-special-effects-soft-luxury-air-whoosh-8-592506/` | ふわっと開く感じにするなら |
| UI_Error | 6 | ビープ音1（選択不可項目を押した時のエラー音） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | 柔らかいかは未確認。きつければ音量とピッチを下げる |
| Poison | 7 | 毒魔法2（まとわりつく液体） | 効果音ラボ [戦闘](https://soundeffect-lab.info/sound/battle/) | 泡の音ではない。合わなければ下の泡の音（#22〜#25）を低めのピッチで |
| ResourceCollect（一番よく鳴る） | 8 | 決定ボタンを押す22（ピコッ。可愛らしい） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | 短いので連続で鳴っても疲れにくそう |
| | 9 | Marimba Bloop 1（2 秒） | Pixabay `/sound-effects/film-special-effects-marimba-bloop-1-188150/` | 頭だけ切って使う |
| | 10 | Kalimba G4（5 秒） | Pixabay `/sound-effects/musical-kalimba-g4-47324/` | 1 音だけ切る。ピッチを毎回少し変えると音階っぽくなる |
| | 11 | アイテムを入手1（お金） | 効果音ラボ [演出・アニメ](https://soundeffect-lab.info/sound/anime/) | 何度も鳴るので、音量はかなり小さく |
| BossSpawn | 12 | チリン（凛とした女性が登場） | 効果音ラボ [演出・アニメ](https://soundeffect-lab.info/sound/anime/) | 怖くせず「何か来た」と知らせる |
| | 13 | 鈴を鳴らすシャン。残響入り | 効果音ラボ [演出・アニメ](https://soundeffect-lab.info/sound/anime/) | |
| | 14 | Celestial Chime Soft – Short（18 秒） | Pixabay `/sound-effects/musical-celestial-chime-soft-short-450958/` | 長いので頭の 2〜3 秒を切る |
| BossDefeat | 15 | アイテムを入手2（お宝ザクザク） | 効果音ラボ [演出・アニメ](https://soundeffect-lab.info/sound/anime/) | 宝箱と分けるなら、こちらはボスに |
| | 16 | 成功音（何かが成功した時） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| Transition（幕が閉じる） | 17 | Slow Swoosh（3 秒） | Pixabay `/sound-effects/film-special-effects-slow-swoosh-567191/` | 幕の動きに合わせてゆっくり |
| | 18 | Minimalist Light Whoosh FX（1 秒） | Pixabay `/sound-effects/film-special-effects-minimalist-light-whoosh-fx-547374/` | |

### 5.2 今の音の差し替え・足し候補

| 枠 | # | 音 | サイト | メモ |
|---|---|---|---|---|
| UI_Click | 19 | 決定ボタンを押す3（柔らかめ） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| | 20 | 決定ボタンを押す34（ポン。柔らかい音） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| | 21 | 決定ボタンを押す23（控え目な決定音） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| BlockBreak（よく鳴る） | 22 | Bubble Pop 04／05／06（各 1 秒） | Pixabay `/sound-effects/people-bubble-pop-04-323580/`・`/sound-effects/film-special-effects-bubble-pop-05-323639/`・`/sound-effects/film-special-effects-bubble-pop-06-351337/` | 3 つを交互に鳴らすと聞き疲れしにくい |
| | 23 | Clean Minimal Pop（1 秒） | Pixabay `/sound-effects/clean-minimal-pop-467466/` | |
| | 24 | soft subtle ui pop sfx | Pixabay `/sound-effects/film-special-effects-soft-subtle-ui-pop-sfx-348820/` | |
| | 25 | soft_pop | Pixabay `/sound-effects/film-special-effects-soft-pop-538611/` | |
| UI_Hover | 26 | カーソル移動1（クセの少ない電子音） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| | 27 | カーソル移動7（可愛いイメージ） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| UI_Purchase | 28 | 決定ボタンを押す28（鉄琴の生演奏） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| | 29 | 決定ボタンを押す29（木琴の生演奏） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | 今の木の音（impactWood）と相性がよさそう |
| | 30 | Kalimba Notification（1 秒） | Pixabay `/sound-effects/film-special-effects-kalimba-notification-638354/` | |
| UI_PurchaseMax | 31 | 決定ボタンを押す21（長めのキラキラした音） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| | 32 | 決定ボタンを押す37（キラリーン） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| RegenHeal | 33 | 回復魔法1（小回復） | 効果音ラボ [戦闘](https://soundeffect-lab.info/sound/battle/) | |
| | 34 | ゲージ回復3（控えめな音） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |
| | 35 | Healing Magic (2)（8 秒） | Pixabay `/sound-effects/film-special-effects-healing-magic-2-378663/` | 頭だけ切る |
| StageClear | 36 | Marimba Win B 3（2 秒） | Pixabay `/sound-effects/musical-marimba-win-b-3-209679/` | |
| GlassHit | 37 | 決定ボタンを押す16（ガラスのような音） | 効果音ラボ [ボタン・システム音](https://soundeffect-lab.info/sound/button/) | |

### 5.3 これから足す音（`SEType` にまだない）

| 用途 | # | 音 | サイト | メモ |
|---|---|---|---|---|
| 宝箱が壊れる | 38 | パパッ（柔らかい演出音） | 効果音ラボ [演出・アニメ](https://soundeffect-lab.info/sound/anime/) | AA が飛び散るのに合わせる |
| 壁の加速帯 | 39 | ステータス上昇魔法2（上昇するイメージ） | 効果音ラボ [戦闘](https://soundeffect-lab.info/sound/battle/) | 加速帯に触れたとき |
| | 40 | ひらめく1（フレクサトーン） | 効果音ラボ [演出・アニメ](https://soundeffect-lab.info/sound/anime/) | 帯が出たとき |
| マイルストーン・図鑑の研究 | 41 | きらきら輝く5（透明感ある輝き） | 効果音ラボ [演出・アニメ](https://soundeffect-lab.info/sound/anime/) | |
| | 42 | Soft Notification（1 秒） | Pixabay `/sound-effects/film-special-effects-soft-notification-131438/` | |
| | 43 | Gentle Reminder Chime（3 秒） | Pixabay `/sound-effects/film-special-effects-gentle-reminder-chime-638363/` | 「NEW」の印が付いたときにも |
| ワクチンを注ぐ | 44 | ステータス治療1（毒回復） | 効果音ラボ [戦闘](https://soundeffect-lab.info/sound/battle/) | 浄化のイメージ |
| ワクチンが完成 | 45 | きらきら輝く4（しゃらーん） | 効果音ラボ [演出・アニメ](https://soundeffect-lab.info/sound/anime/) | |
| ワクチンを撒く | 46 | きらきら輝く2（ウインドチャイム・長め） | 効果音ラボ [演出・アニメ](https://soundeffect-lab.info/sound/anime/) | エンドロールの前に |
| | 47 | Soft Bell Air – Short（27 秒） | Pixabay `/sound-effects/soft-bell-air-short-450961/` | 長いので切る |

### 5.4 パックでまとめて手に入るもの（CC0）

1 つずつ選ぶより、同じパックからそろえると音色がそろう。ファイル名はページに載っていないので、落としてから選ぶ。

| パック | 数 | 中身 | URL |
|---|---|---|---|
| Kenney Interface Sounds | 100 | 今の `click_001`・`glass_002`/`006` が入っているパック。同じシリーズの別番号から選べば、今の音と自然にそろう | https://kenney.nl/assets/interface-sounds |
| Kenney Impact Sounds | 130 | 今の `impactWood_light_000` が入っているパック。木・柔らかい物を叩く音 | https://kenney.nl/assets/impact-sounds |
| Kenney Casino Audio | 50 | チップが触れ合う音。資源の回収（ResourceCollect）に合いそう | https://kenney.nl/assets/casino-audio |
| Kenney Music Jingles | 85 | 短いジングル。クリア・ボス撃破・レベルアップに | https://kenney.nl/assets/music-jingles |
| ObsydianX Interface SFX Pack 1 | 200 以上 | 決定・戻る・カーソル・エラーの音が、何種類かの雰囲気ごとにそろっている。作者いわく PS1 時代の RPG 風で明るめなので、柔らかい種類だけを選ぶ（Pack 2・3 はクレジットが必要な CC BY） | https://obsydianx.itch.io/interface-sfx-pack-1 |

### 5.5 規約（5 章で使ったサイト）

- **効果音ラボ**：各ページに「フリー、商用利用無料、クレジット表記・リンク不要」とある。細かい規約は https://soundeffect-lab.info/agreement/ （4 章の表も参照）。
- **Pixabay**：商用可、クレジット不要。音だけを単体で売ったり配ったりするのは禁止。1 音ずつのページで、作者が Content ID に登録していないかを確かめる（4 章の表）。
- **Kenney・ObsydianX Pack 1**：CC0（クレジット不要）。
- **外したもの**：OpenGameArt の CC0 の泡の音は、ページを開けず中身を確かめられなかったので外した。JDSherbert・Leohpaz・Shapeforms は無料だが、クレジットが必要、またはライセンスを確かめられなかった。

## 6. 人が作った BGM の候補（Audiostock、2026-11-25）

今の BGM のうち、Pixabay の 3 曲は AI で作った曲だった（Pixabay のページに「AIが生成」と出る。「To my precious person」は YouTube の Content ID にも登録されていて、実況や動画に権利の申し立てが付くおそれがある）。人が作った曲に替えるための候補。

- **選び方**：今の 2 曲の雰囲気に近いものを、Audiostock の題名・タグで選んだ。音はまだ聴いていない。
  - 「Soft Machine」：Lo-fi、心地よい、穏やか。
  - 「To my precious person」：ゆったりした Lo-fi hip hop、温かいジャズの和音（エレピ）、力の抜けたグルーヴ。
- **外したもの**：和風（琴）、シティポップ、歌入り、暗い・切なさの強いもの、ファンキーなもの。
- **ページ**：表の No. から、Audiostock の曲のページ（試聴できる）を開ける。値段は単品購入（税込）。候補はすべて「YouTube安心」の印つき。
- 今の再生は「1 曲を最後まで流して、無音をはさんで次の曲」なので、ループ用の版はなくてよい。

### 6.1 「Soft Machine」に近い（ふんわり・落ち着く）

| No. | 題名 | 作者 | 長さ | 値段 |
|---|---|---|---|---|
| [1012934](https://audiostock.jp/audio/1012934) | 優しく、残響が心地良いLo-fi系BGM | 音楽家のうさちゃん | 2:24 | ¥3,630 |
| [1637661](https://audiostock.jp/audio/1637661) | 脱力・リラックスLo-fiチルBGM | BGM Studio | 3:14 | ¥3,630 |
| [1033247](https://audiostock.jp/audio/1033247) | Lo-Fiなリラックスできるチルビート | harryfaoki | 3:20 | ¥3,630 |
| [946705](https://audiostock.jp/audio/946705) | Lo-Fiビート＿チル＿リラックス | harryfaoki | 4:07 | ¥3,630 |
| [1257232](https://audiostock.jp/audio/1257232) | ゆったりとチルなLo-Fiビート | カガヤマシュンスケ | 4:24 | ¥3,630 |
| [966914](https://audiostock.jp/audio/966914) | 柔らかい雰囲気のLo-fiヒップホップ | Mikrostatik | 2:24 | ¥2,420 |
| [1549046](https://audiostock.jp/audio/1549046) | 浮遊感のあるソフトなLo-Fiチル | RELOInstrument | 3:01 | ¥3,630 |
| [1048128](https://audiostock.jp/audio/1048128) | まったりチル　lo-fi HIPHOP | のる | 2:08 | ¥3,630 |
| [1015744](https://audiostock.jp/audio/1015744) | 植物園をイメージしたLo-Fi系BGM | 音楽家のうさちゃん | 2:25 | ¥2,420 |
| [1185117](https://audiostock.jp/audio/1185117) | 隠れ家での休息 Lo-Fi Hiphop | 音楽家のうさちゃん | 4:21 | ¥3,630 |
| [1204428](https://audiostock.jp/audio/1204428) | チルアウト ローファイ リラックス 休日 | SKUNK | 3:03 | ¥3,630 |
| [1191512](https://audiostock.jp/audio/1191512) | 落ち着いた雰囲気のローファイヒップホップ | SheepMusik | 2:27 | ¥2,420 |
| [1419897](https://audiostock.jp/audio/1419897) | Lo-Fiチル・Beats/Piano | tono | 2:32 | ¥3,630 |

### 6.2 「To my precious person」に近い（エレピ・ジャズの和音）

| No. | 題名 | 作者 | 長さ | 値段 |
|---|---|---|---|---|
| [1425180](https://audiostock.jp/audio/1425180) | Lo-Fiなエレピとシンセのチルなグルー | Synthnoid | 1:39 | ¥3,630 |
| [943740](https://audiostock.jp/audio/943740) | エレピとミュートTpのLo-Fiチル | forvarme | 2:32 | ¥2,420 |
| [1391057](https://audiostock.jp/audio/1391057) | ジャジーヒップホップ、lo-fi、エレピ | grooove! | 1:39 | ¥3,630 |
| [1515195](https://audiostock.jp/audio/1515195) | エレピを使用したLo-fi beats | yaco | 2:28 | ¥3,630 |
| [882793](https://audiostock.jp/audio/882793) | チルアウト・ローファイ・カフェ・エレピ | Yu. | 2:04 | ¥3,630 |
| [1602564](https://audiostock.jp/audio/1602564) | エレピが奏でる大人のローファイチル♪ | Junk_Channel | 3:33 | ¥3,630 |
| [1114235](https://audiostock.jp/audio/1114235) | チルエモいエレピが心地良いローファイ風 | SUNNY HOOD STUDIO | 3:48 | ¥3,630（1:10 の短い版 [1114236](https://audiostock.jp/audio/1114236) は ¥2,420） |
| [1577568](https://audiostock.jp/audio/1577568) | リラックスした雰囲気のローファイジャズ | まえのめり48 | 3:00 | ¥3,630 |
| [1585566](https://audiostock.jp/audio/1585566) | リラックスした雰囲気のローファイジャズ | まえのめり48 | 2:12 | ¥3,630 |
| [1563149](https://audiostock.jp/audio/1563149) | 清涼感のあるチルなジャズ系ヒップホップ | LiberakunSound | 2:26 | ¥3,630 |
| [1649371](https://audiostock.jp/audio/1649371) | 落ち着いた郷愁感のチルホップ。 | Kazuoki Fujita | 3:15 | ¥3,630 |
| [1319137](https://audiostock.jp/audio/1319137) | 大人でチル・ジャズLoFiなBGM | パンダの中のパンダ | 2:58 | ¥3,630 |
| [1316951](https://audiostock.jp/audio/1316951) | 大人でチル・ジャズLoFiなBGM | パンダの中のパンダ | 2:27 | ¥3,630 |

### 6.3 Audiostock の使用条件（2026-11-25 に読んだもの）

- **ゲームでの利用**：単品購入でも、定額制のスタンダードプラン（月々 2,365 円、年間一括）でも使える。動画配信者プラン（月々 858 円）はゲームに使えない（[ライセンス](https://audiostock.jp/help/license)）。
- **クレジット**：表記の義務はない。できればと頼まれている（[FAQ](https://help.audiostock.jp/faq/credit-notation-customer)）。
- **別のゲームでの再利用**：単品購入なら、本人が使う形で何度でも使える。定額制は、契約中に作品作りに使った曲なら、解約後も使える（[FAQ](https://help.audiostock.jp/faq/bgm-for-game-use)）。
- **AI**：AI 作曲サービス（Suno など）で作った曲は登録できない。作曲や編曲の一部に使った場合も同じ（[FAQ](https://help.audiostock.jp/faq/using-the-ai-composition)）。
- **Content ID**：クリエイターが Content ID で広告収入を得たり利用を制限したりするのは控えるよう、Audiostock がクリエイターに求めている（[FAQ](https://help.audiostock.jp/faq/youtube-content-id-registration)）。
- **「YouTube安心」の印**：意味を説明したページは読めていない。上の方針から、動画で使っても申し立てが付きにくい曲の印だと考えている。実況・配信まで大丈夫かは、買う前に問い合わせて文書でもらっておくと安心。
- **禁止**：曲を大きく作り変えること（音量・フェード・ループの処理、軽い音質調整は可）。曲そのものを売ったり、ダウンロードさせて使わせたりすること（[FAQ](https://help.audiostock.jp/faq/examples-that-cannot-be-used)）。
- **買い方の目安**：単品は 1 曲 ¥2,420〜¥3,630。7〜8 曲より多く買うなら、スタンダードプランを 1 年（約 28,000 円）契約して、その間に使う曲を決めるほうが安い。

## 7. 出どころがわからない効果音と、似た音の候補（2026-12-09）

`Assets/SE/` の `SE_` で始まる音のうち、どこから手に入れたかの記録がないものを調べた。発売前に、出どころがはっきりした音へ差し替えられるようにするため。

### 7.1 わかったこと

ファイルに埋め込まれた情報（ogg のコメント）から、次は **Kenney の音（CC0）** だとわかった。`ARTIST=KenneyG`、または Kenney が使っている「Sound generated by GameSynth from Tsugi」が入っている。

| ファイル | 使っている枠 |
|---|---|
| `SE_UI_Hover.ogg` | UI_Hover |
| `SE_UI_Enhance_2.ogg` | UI_Purchase |
| `SE_BlockHit.ogg` | BlockHit・BlockHitCritical・BlockBreak |
| `SE_ArmerHit.ogg` | ArmorDeflect（GameSynth の印だけ。Kenney の Impact Sounds だと思われる） |
| `SE_Explode_2.ogg` | Explosion |
| `SE_GlassHit.ogg` | GlassHit |
| `x4.ogg` | 使っていない |

出どころがわからず、**今使っている**のは次の 7 つ。音の特徴は、ファイルを解析して出した（長さは、鳴っている部分だけ）。

| ファイル | 使っている枠 | 音の特徴 |
|---|---|---|
| `SE_UI_Click.mp3` | UI_Click | 0.015 秒のごく短い「ぷちっ」。約 1.1 kHz の音と 6 kHz のカチッが重なる。ファイルは 1 秒あり、あとは無音 |
| `SE_UI_Enhance_max.mp3` | UI_PurchaseMax | 0.35 秒の明るい「キラキラン」。高い音（4〜8 kHz）を 3 回すばやく鳴らして余韻が残る |
| `SE_BallLaunch.mp3` | BallLaunch | 0.06 秒の「ぽっ」。純音に近く、約 500 Hz から 1 kHz へ上がる |
| `SE_RegenHeal.mp3` | RegenHeal | 0.57 秒の「ピロリロリン」。高い音（3〜7 kHz）の粒が 6〜8 回つづく |
| `SE_Laser_2.ogg` | Laser | 0.2 秒の「シュッ」。ノイズの多い音で、7 kHz から 4 kHz へ下がる |
| `SE_UI_StageClear.ogg` | StageClear | 0.37 秒。柔らかい電子音が 6 段で上がる（約 260 Hz → 610 Hz） |
| `SE_UI_StageDefeat.ogg` | StageFail | StageClear を**逆再生した音**（6 段で下がる） |

- StageClear と StageFail は、音の高さが等しい間隔（約 65 Hz ずつ）で上がるので、sfxr／bfxr のような音を作るツールで作った音だと思われる。自分で作った音なら、そのまま使ってよい。
- 使っていない音のうち、`SE_UI_Enhance.ogg` は LMMS（作曲ソフト）で書き出した音。`SE_Explode.mp3`・`SE_Laser.mp3`・`x1`・`x3`・`x5` は出どころがわからない。使わないなら消してよい。

### 7.2 似た音の候補

**手元の Kenney Interface Sounds**（`Assets/asset/kenney_interface-sounds/`、CC0）は、解析した特徴（長さ・音の高さ・上がるか下がるか）を比べて、近い順に並べた。まだ聴いていないので、差し替える前に聴いて決める。

| 枠 | 手元の Kenney（近い順） | ほかの候補 |
|---|---|---|
| UI_Click | `click_004`（長さと高さがいちばん近い）・`select_007` | Kenney Interface Sounds の全体（手元は一部だけ）の `click_*`・`tick_*` |
| UI_PurchaseMax | `confirmation_003`・`maximize_002`・`maximize_001`（どれも上がる明るい音） | Qvantor「Rare Item Found」（3 章） |
| BallLaunch | `drop_002`（長さ・高さ・上がり方が近い） | Kenney Interface の `pluck_001`・`002`（3 章） |
| RegenHeal | `confirmation_002`（近いものは少ない） | Qvantor「Heal Restore」（3 章）。Kenney Digital Audio の `phaserUp*` |
| Laser | `minimize_001`（高さの下がり方が近い）・`minimize_005` | Kenney Digital Audio の `laser*`・`zap*`。Kenney Sci-fi Sounds の `laserSmall_*` |
| StageClear | `maximize_008`（高さが同じくらいで、上がる）・`confirmation_001` | Kenney Digital Audio の `powerUp*`（12 個ある） |
| StageFail | `minimize_008`（`maximize_008` の逆の音） | Kenney Digital Audio の `powerDown*` |

- **Kenney Digital Audio**（CC0、[kenney.nl](https://kenney.nl/assets/digital-audio)）：シンセで作った電子音のパック。中身は 7.3 で調べた。
- **Kenney Interface Sounds の全体**：手元には 34 個しか入っていない。全体を入れると、`click_*`・`tick_*`・`pluck_*` からも選べる。
- `maximize_*` と `minimize_*` は、同じ番号どうしが逆再生の組になっているようだ（`001` と `008` で、高さの上がり方と下がり方が逆になっているのを確かめた）。StageClear と StageFail も同じ作りなので、`maximize_008`／`minimize_008` の組に替えると、今の関係のまま差し替えられる。

### 7.3 Kenney Digital Audio の中身（2026-12-09 に落として調べた）

- **中身**：ogg が 62 個。`laser1`〜`9`、`phaserUp1`〜`7`、`phaserDown1`〜`3`、`phaseJump1`〜`5`、`powerUp1`〜`12`、`pepSound1`〜`5`、`zap*`、`spaceTrash1`〜`5`、`highUp`・`highDown`・`lowDown`・`lowRandom`・`lowThreeTone`・`tone1`・`twoTone*`・`threeTone*`。
- **置き場所**：`Assets/asset/kenney_digital-audio/Audio/` に 62 個すべてを入れた（2026-12-09）。`License.txt` も同じフォルダの上に置いた。zip の中のプレビュー（`Preview.ogg`）とリンクのファイルは入れていない。
- **ライセンス**：同じ zip の `License.txt` に CC0 とある。商用で使えて、クレジットは「あるとうれしいが、なくてよい」。
- **今の音と同じファイルは無かった**。出どころのわからない 7 つは、このパックの音ではない。
- **選び方**：時間ごとの音の高さを 0.03 秒おきに出して、今の音と比べた。まだ聴いていない。

| 枠 | 今の音の高さ | 近い音 | 近い点・違う点 |
|---|---|---|---|
| StageClear | 0.36 秒で 260 → 600 Hz に上がる | **`phaserUp2`**（0.28 秒、260 → 600 Hz）・`pepSound3`（0.29 秒、340 → 730 Hz） | `phaserUp2` は高さの幅がほぼ同じ。今の音は段になって上がるが、こちらはなめらかに上がる |
| StageFail | 0.36 秒で 600 → 260 Hz に下がる | **`phaserDown3`**（0.36 秒、690 → 170 Hz）・`phaserDown1`（0.32 秒、600 → 340 Hz） | `phaserDown3` は長さが同じ。下がる幅は少し大きい |
| RegenHeal | 0.57 秒、高い音（3〜7 kHz）の粒が何回もつづく | **`powerUp12`**（0.63 秒、約 3.7 kHz の音が何回か鳴る）・`powerUp3` | `powerUp12` は長さも高さも近い。粒の数は少ない |
| UI_PurchaseMax | 0.2 秒、4 → 8 kHz に段で上がる | **`powerUp9`**（0.28 秒、1 → 2.5 kHz に段で上がる）・`powerUp8`・`powerUp7` | 段で上がる形は同じ。高さは今の音の 4 分の 1 くらいで、少し落ち着いた音になる |
| Laser | 0.2 秒、ノイズっぽい音が 7 → 4 kHz に下がる | `laser8`・`laser7`（0.5 秒、3 kHz から下がる） | このパックのレーザーは「ピュン」という澄んだ音で、今の「シュッ」とは違う。今の感じのままにするなら、Interface Sounds の `minimize_001` のほうが近い |
| BallLaunch | 0.06 秒、650 → 980 Hz に上がる | `highUp`（0.35 秒、600 Hz から上がる）の頭だけを切る | 0.1 秒より短い音は無い。Interface Sounds の `drop_002` のほうが近い |
| UI_Click | 0.015 秒の「ぷちっ」 | なし | Interface Sounds の `click_004` を使う |

- まとめると、このパックから選ぶのは StageClear・StageFail・RegenHeal・UI_PurchaseMax の 4 つ。Laser・BallLaunch・UI_Click は Interface Sounds（7.2）から選ぶ。


### 7.4 音の好み（2026-12-09）

- Digital Audio の音は、聴いてみて**どれも合わなかった**。シンセの電子音は、このゲームには強すぎる。
- ほしいのは、lofi の曲に入っているような、**さりげない優しい音**。目安は Interface Sounds の `glass_002` で、長さ 0.08 秒、約 2 kHz の澄んだ音が 1 回だけ鳴り、すぐ（約 25 ms で）消える。
- 手元の Interface Sounds で、`glass_002`（と `glass_006`・`impactWood_light_000`）に近い音を、長さ・高さ・澄み具合・消える速さで比べた。まだ聴いていない。

| 近い音 | 長さ | 中心の高さ | 似ている点 |
|---|---|---|---|
| `glass_003` | 0.09 秒 | 約 2.0 kHz | `glass_002` とほぼ同じ作り。いちばん近い |
| `glass_001` | 0.17 秒 | 約 2.0 kHz | 同じ高さで、余韻が少し長い |
| `select_002` | 0.03 秒 | 約 2.5 kHz | 短い。`glass_006` に近い |
| `select_005` | 0.17 秒 | 約 2.4 kHz | 余韻が少し長い |
| `select_006` | 0.15 秒 | 約 1.2 kHz | 少し低め |
| `drop_002`・`drop_003` | 0.08 秒 | 約 0.8 kHz | 低くて丸い。`impactWood_light_000` に近い |
| `minimize_009`・`maximize_009` | 0.2 秒 | 約 1.35 kHz | 澄んだ音で、高さが少し動く |

- 手元の Interface Sounds は全体の一部（34 個）だけ。全体には `glass_*`・`drop_*`・`tick_*`・`pluck_*` がもっとある。Kenney Impact Sounds の `impactGlass_light_*`・`impactBell_*`・`impactWood_light_*` も、同じ調子の候補になる（どちらも CC0）。

### 7.5 Pixabay で探した、`glass_002` に近い音（2026-12-10）

- **探し方**：Pixabay で 15 の言葉（glass tap・glass ding・soft click・soft pop・marimba・kalimba・wood tap・bubble pop・soft notification・xylophone・water drop・pluck・soft ui・bell tap・music box）を検索した。各検索の 1 ページ目から 2 秒以下の音を集め、重なりを除いて約 100 個にした。ブラウザの中で試聴用の音を読み込み、7.4 と同じ物差し（鳴っている長さ・中心の高さ・ノイズっぽさ・消える速さ・鳴る回数）で `glass_002` と比べた。ファイルは落としていない。
- **AI で作った音は外した**：ページに「AI generated」と出る音（Vadim_Makes_Sound の「Soft App Button Tap Sound」#2・#3・#5）は、比べると近かったが外した（6 章と同じ理由）。下の音は、どれもページに AI の印も Content ID の記載もなかった。
- まだ聴いていない。数字が近くても、聴くと違うことがある（Digital Audio のときのように）。
- URL は `https://pixabay.com` を省いて書いた。

| 近さ | 音／作者 | 鳴っている長さ | 中心の高さ | URL |
|---|---|---|---|---|
| 1 | Pop／SoundReality | 0.11 秒 | 1.4 kHz | `/sound-effects/film-special-effects-pop-423717/` |
| 2 | Pop Sound／SoundReality | 0.11 秒 | 1.4 kHz | `/sound-effects/film-special-effects-pop-sound-423716/` |
| 3 | Bubble Pop 06／Universfield | 0.06 秒 | 0.9 kHz | `/sound-effects/film-special-effects-bubble-pop-06-351337/` |
| 4 | drop03／freesound_community | 0.15 秒 | 1.3 kHz | `/sound-effects/musical-drop03-82909/` |
| 5 | Water Drop Stereo／TanwerAman | 0.09 秒 | 1.1 kHz | `/sound-effects/film-special-effects-water-drop-stereo-257180/` |
| 6 | Bubble Pop 04／Universfield | 0.04 秒 | 0.9 kHz | `/sound-effects/people-bubble-pop-04-323580/` |
| 7 | Pop Tap Click FX／Virtual_Vibes | 0.09 秒 | 0.9 kHz | `/sound-effects/film-special-effects-pop-tap-click-fx-383733/` |
| 8 | Water Drip／freesound_community | 0.15 秒 | 0.8 kHz | `/sound-effects/film-special-effects-water-drip-45622/` |
| 9 | Bubble Pop 05／Universfield | 0.21 秒 | 1.4 kHz | `/sound-effects/film-special-effects-bubble-pop-05-323639/` |
| 10 | bubble pop／u_xio2tir4to | 0.18 秒 | 1.5 kHz | `/sound-effects/film-special-effects-bubble-pop-389501/` |
| 11 | UI Tap Soft Short／SoundShelfStudio | 0.18 秒 | 1.0 kHz | `/sound-effects/film-special-effects-ui-tap-soft-short-514599/` |
| 12 | Soft UI Click／Universfield | 0.21 秒 | 1.9 kHz | `/sound-effects/film-special-effects-soft-ui-click-147352/` |
| 13 | Bubble Pop 08／Universfield | 0.22 秒 | 1.0 kHz | `/sound-effects/film-special-effects-bubble-pop-08-351339/` |
| 14 | Glass ding／freesound_community | 0.23 秒 | 4.0 kHz | `/sound-effects/film-special-effects-glass-ding-85786/` |
| 15 | glass bottle flick／freesound_community | 0.23 秒 | 3.9 kHz | `/sound-effects/film-special-effects-glass-bottle-flick-105357/` |
| 16 | Notification Ping／DRAGON-STUDIO | 0.28 秒 | 2.5 kHz | `/sound-effects/film-special-effects-notification-ping-372479/` |

- 上のほう（1〜11）は、短くて澄んだ「ぽっ」「ぷつっ」という音。`glass_002` より少し低い（約 1 kHz）。ガラスの「ちん」に近い高さがほしいなら、12・14・15・16 のほうが近い（ただし余韻が少し長い）。
- Universfield の Bubble Pop は 04〜09 がそろっていて、同じ作者で音色をそろえやすい。
- ファイルの長さは 1〜2 秒あるが、ほとんどは無音。使うときは頭と後ろを切る。

### 7.6 レーザーと宝箱の枠を分けた（2026-12-10）

`SEType` に 4 つの枠を足した。音を選ぶまでは、今と同じ音を仮に入れてある（鳴り方は前と変わらない）。

| 枠 | 鳴るとき | 仮に入れた音 |
|---|---|---|
| `Laser`（107） | 縦のレーザー（今までどおり） | `SE_Laser_2` |
| `LaserRow`（116） | 横のレーザー | `SE_Laser_2` |
| `LaserCross`（117） | 斜め十字のレーザー | `SE_Laser_2` |
| `ChestHit`（118） | 宝箱に当たった（壊れていないとき）。会心でも同じ音 | `SE_BlockHit` |
| `ChestBreak`（119） | 宝箱を壊した | `SE_BlockHit` |

- 宝箱が壊れる音の候補は 5.3 の「パパッ」（効果音ラボ）と、3 章の「宝箱が開く」。

### 7.7 自分で作ったレーザーの音（2026-12-10）

`SE_Laser_2` をもとに、イメージを変えたレーザーの音を 5 つ作った。作り方は `SoundGen/laser_gen.py`（Python と numpy で波形を計算する）。`python3 SoundGen/laser_gen.py` を実行すると、`Assets/SE/Gen/` に書き出し直す。自分で作った音なので、ライセンスの心配はない。まだ聴いていない。

**元の音**：0.21 秒。澄んだ音が 7.1 kHz から 3.7 kHz へまっすぐ下がり、8 kHz より上のシャーというノイズが 3 割ある鋭い「しゅぴっ」。40 ms で一番大きくなり、170 ms あたりでもう一度小さくふくらむ。

| ファイル | 長さ | 高さ | イメージ | 向いていそうな枠 |
|---|---|---|---|---|
| `SE_Laser_gen_A_soft` | 0.24 秒 | 2.5 → 0.9 kHz | やわらかい「ぴゅん」。元の下がり方を 1 オクターブ半低くして、ノイズをほぼ消した | 縦（`Laser`） |
| `SE_Laser_gen_B_glass` | 0.32 秒 | 約 1.9 kHz（少しだけ下がる） | ガラスの光線。ベルのような響きが「きらん」と消える。`glass_002` に近い調子 | どれでも |
| `SE_Laser_gen_C_sweep` | 0.30 秒 | 1.6 → 0.7 kHz | こもった「すーっ」。ゆっくり大きくなって、横に流れていく | 横（`LaserRow`） |
| `SE_Laser_gen_D_double` | 0.26 秒 | 2.4 → 1.1 kHz と 3.0 → 1.3 kHz | 「ぴぴゅっ」。下がる音を 0.045 秒ずらして 2 本重ねた | 十字（`LaserCross`） |
| `SE_Laser_gen_E_round` | 0.22 秒 | 3.6 → 1.85 kHz | 元の形（下がり方と 2 回目のふくらみ）のまま、1 オクターブ下げてシャーを弱めた | 縦（`Laser`） |

- 大きさは、元の音（rms 0.097）に近い rms 0.11 にそろえた（B だけは山が高いので 0.095）。
- 直したいときは `laser_gen.py` の数字を変える。高さは `sweep(始まり, 終わり, 長さ, 曲がり方)`、余韻は `env(…, 立ち上がり, 消える速さ)`。

### 7.8 SE_Laser_2 のシャーを減らした版（2026-12-10）

元の `SE_Laser_2` から、高いシャーという音を減らした。作り方は `SoundGen/laser_denoise.py`。`python3 SoundGen/laser_denoise.py` を実行すると、`Assets/SE/Gen/` に書き出し直す（macOS の `afconvert` で元の ogg を読む）。まだ聴いていない。

元の音の澄んだ成分は、0.185 秒かけて 7.1 kHz から 3.66 kHz へなめらかに下がっている。その高さの線を拾い、線からの離れ方で残す量を変えた。3 つとも長さ・高さの動き・大きさの変わり方は元のまま。

| ファイル | やったこと | 9 kHz より上 | 2.5 kHz より下 |
|---|---|---|---|
| 元の `SE_Laser_2` | ― | 6.3% | 15.3% |
| `SE_Laser_2_nohiss` | 澄んだ音より 1.5 kHz 上から先だけを切った。シャーだけ消えて、ほかは元のまま | 0% | 16.4% |
| `SE_Laser_2_clean` | 澄んだ音の ±0.5 kHz だけを残し、ほかは 15% にした。ざらつきがかすかに残る | 0% | 0.5% |
| `SE_Laser_2_pure` | 同じ高さの動きと大きさの変わり方で、ノイズの無い音だけを作り直した | 0% | 0% |

- 割合は、音の強さ（エネルギー）全体に対するもの。
- 大きさ（rms）は元にそろえた。シャーの分の鋭い山が消えたので、一番大きいところは元の 0.89 から 0.26〜0.38 に下がっている。

### 7.9 自分で作った毒沼の音（2026-12-10）

毒のボールが沼を置いたときに 1 回鳴る `Poison`（108）の音。今はこの枠に音が入っていないので、何も鳴っていない。作り方は `SoundGen/poison_gen.py`。`python3 SoundGen/poison_gen.py` を実行すると、`Assets/SE/Gen/` に書き出し直す。まだ聴いていない。

- 泡の音は、鳴った直後に高さが少し上がる（小さい泡ほど高い）。これを短いサイン波で作り、こもったノイズの「じゅわっ」と組み合わせた。
- チルな調子に合うよう、4 kHz より上の音はほぼ入れていない。大きさはほかの音より前に出ないよう、rms 0.08 にした。

| ファイル | 長さ | イメージ |
|---|---|---|
| `SE_Poison_gen_A_bubbles` | 0.21 秒 | 「ぽこぽこぽこ」。泡が 3 つ、間を詰めて鳴る。だんだん小さく、少し高くなる |
| `SE_Poison_gen_B_fizz` | 0.22 秒 | 「じゅわっ」。こもったノイズが短く広がって下がり、小さな泡が 2 つはじける |
| `SE_Poison_gen_C_gloop` | 0.20 秒 | 「ぼこっ」。低くて大きな泡（170 Hz から上がる）が 1 つ。すぐあとに小さな泡が 1 つ |
| `SE_Poison_gen_D_tiny` | 0.18 秒 | 「ぷくぷく」。高めの小さな泡が細かく 4 つ。いちばん目立たない |

- 2026-12-10 に「ほかの音もたくさん鳴っているので、さっと終わるように」と言われ、0.4〜0.6 秒から 0.2 秒前後に詰めた（泡の数を減らし、間と余韻を短くした）。音が消えたところでファイルを切っている。
- C の大きな泡は低いので、ノートパソコンや小さなスピーカーでは聞こえにくいかもしれない。

### 7.10 レーザーが続けて鳴るときのうるささを抑えた（2026-12-10）

`SE_Laser_gen_A_soft`・`SE_Laser_gen_D_double` は気に入られたが、続けて鳴るとかなりうるさかった。レーザーはボールが当たるたびに出るので、前の設定（0.06 秒あけば鳴らす、同時に 2 つまで）では 1 秒に十数回鳴り、0.25 秒ほどの音が重なり続けていた。

**1. 続けて鳴るほど小さくするしくみ**（`SoundManager.PlaySE`）

- `SESetting` に 4 つの項目を足した。`repeatWindow` が 0 の音（レーザー以外すべて）は今までどおり。

| 項目 | レーザーの値 | 意味 |
|---|---|---|
| `repeatWindow` | 0.35 秒 | 前の呼び出しからこの秒数以内なら「続けて鳴った」と数える。あくと 0 回に戻る |
| `repeatVolumeStep` | 0.8 | 続けて鳴った回数ごとに音量に掛ける（2 回目 80%、3 回目 64%…） |
| `repeatMinVolume` | 0.35 | 音量の下限（1 回目に対する割合） |
| `repeatPitchStep` | 0.02 | 回数ごとに高さを 2% 下げる（4 回分、8% まで） |

- 間引いて鳴らさなかった呼び出しも数える。たくさん当たっている間は、小さいままになる。
- 縦・横・十字のレーザーは、まとめて数える（交互に鳴っても小さくなる）。
- あわせて、`minInterval` を 0.06 → 0.08 秒に、`pitch` の幅を 0.95〜1.05 → 0.94〜1.06 に広げた。

**2. 続けて鳴らす用の短い音**（`SoundGen/laser_gen.py`。`python3 SoundGen/laser_gen.py A_short D_short` で、この 2 つだけ書き出し直す）

| ファイル | もとにした音 | 長さ（聞こえる部分） | 1 回の音の強さ |
|---|---|---|---|
| `SE_Laser_gen_A_short` | `A_soft`（0.24 秒、聞こえる部分 0.16 秒） | 0.12 秒（0.07 秒） | もとの約 30% |
| `SE_Laser_gen_D_short` | `D_double`（0.26 秒、聞こえる部分 0.17 秒） | 0.13 秒（0.09 秒） | もとの約 30% |

- 雰囲気はそのままで、高さを少し下げ（A：2.1 → 0.85 kHz、D：1.9 → 0.9 kHz と 2.4 → 1.1 kHz）、すぐ消えるようにし、4 kHz より上をなだらかに落とした。
- 音そのものが 1〜2.5 kHz を下がっていく形なので、その帯の割合は変わっていない。下がったのは 1 回の強さと長さ。

**今の割り当て**：`Laser`・`LaserRow` が `A_short`、`LaserCross` が `D_short`。ユーザーが選んだ割り当て（縦・横が A、十字が D）をそのまま短い版に替えた。もとの `A_soft`・`D_double` は `Assets/SE/` に残してあるので、Inspector で戻せる。

### 7.11 当たりの音は全部鳴らす（2026-12-10）

`BlockHit`（当たり）は、間引かずに全部鳴らす。細かい音が重なって ASMR のようになるのが心地よい、という好み。レーザー（7.10）とは逆の扱い。

- `minInterval` を 0.03 → 0 秒（0 なら間引かない）、`maxVoices` を 4 → 6 にした。音量（0.5）と高さのゆらぎ（0.9〜1.1）はそのまま。
- 音（`SE_BlockHit`）は 0.01 秒しかないので、全部鳴らしても重なり続けることはほとんどない。
- 会心の当たり（`BlockHitCritical`）は前のまま（0.05 秒あけて、同時に 2 つまで）。

### 7.12 ASMR の題材の音（2026-12-10）

ASMR でよく使われる題材を 10 個選んで、音を作った。当たり（7.11）のような、細かく重なって心地よい音の候補。作り方は `SoundGen/asmr_gen.py`。`python3 SoundGen/asmr_gen.py` で全部、`python3 SoundGen/asmr_gen.py 03_water_drop` のように名前を並べるとその音だけを、`Assets/SE/Gen/ASMR/` に書き出し直す。まだ聴いていない。

- 叩く音は「いくつかの高さのサイン波が、それぞれの速さで消えていく」で作った。物ごとに、高さの比と消える速さを変えている。叩いた瞬間の「こつ」は、ごく短いノイズで足した。
- どれも短くし、6 kHz より上の音とざらつきはほとんど入れていない。大きさは rms 0.06 にそろえた（当たりより少し控えめ）。

| ファイル（`SE_ASMR_…`） | 題材 | 長さ | 一番強い高さ | 消えるまで |
|---|---|---|---|---|
| `01_glass_tap` | ワイングラスを指先で叩く「ちん」 | 0.35 秒 | 2.3 kHz | 0.27 秒 |
| `02_wood_tap` | 木のブロックを叩く「こっ」 | 0.12 秒 | 0.62 kHz | 0.055 秒 |
| `03_water_drop` | 水滴「ぴちょん」（鳴った直後に高さが上がる） | 0.09 秒 | 1.7 kHz | 0.055 秒 |
| `04_bubble_wrap` | プチプチをつぶす「ぷちっ」 | 0.05 秒 | 0.38 kHz（中心は 1.8 kHz） | 0.025 秒 |
| `05_marble_click` | ビー玉どうしが当たる「かちっ」（ほぼ同時に 2 回） | 0.09 秒 | 3.1 kHz | 0.045 秒 |
| `06_ceramic_tap` | 陶器のカップを叩く「こん」 | 0.22 秒 | 1.35 kHz | 0.135 秒 |
| `07_ice_clink` | グラスの中の氷「からん」（小さく 3 回） | 0.20 秒 | 3.0 kHz | 0.13 秒 |
| `08_soft_key` | やわらかいキーボードの「とこっ」 | 0.08 秒 | 0.21 kHz | 0.045 秒 |
| `09_nail_tap` | プラスチックを爪で叩く「とっ」 | 0.06 秒 | 0.95 kHz | 0.03 秒 |
| `10_kalimba` | カリンバ「ぽろん」 | 0.45 秒 | 0.88 kHz | 0.43 秒 |

- 当たりのように何度も鳴らすなら、短い 02・03・04・08・09 が向いていそう。01・06・10 は余韻があるので、宝箱や購入など、たまに鳴る音向き。
- 08 は低いので、小さなスピーカーでは聞こえにくいかもしれない。

**追加の 20 個（2026-12-12）**：前の 10 個が「結構いい」とのことで、同じ作り方で足した。前の 10 個は変わっていない。

| ファイル（`SE_ASMR_…`） | 題材 | 長さ | 一番強い高さ | 消えるまで |
|---|---|---|---|---|
| `11_pencil_desk` | 鉛筆の先で机を叩く「とっ」 | 0.06 秒 | 1.1 kHz | 0.025 秒 |
| `12_chopsticks` | お箸どうしが当たる「かちっ」 | 0.07 秒 | 1.8 kHz | 0.04 秒 |
| `13_pebble_clack` | 小石どうしが当たる「こちっ」 | 0.04 秒 | 2.2 kHz | 0.015 秒 |
| `14_cork_pop` | コルクを抜く「ぽん」 | 0.12 秒 | 0.38 kHz | 0.07 秒 |
| `15_coin_tap` | 小さな硬貨を指ではじく「ちん」 | 0.25 秒 | 3.2 kHz | 0.18 秒 |
| `16_wind_chime` | 風鈴「ちりん」（2 回当たる） | 0.65 秒 | 1.57 kHz | 0.6 秒 |
| `17_page_flip` | 本のページをめくる「ぱらっ」 | 0.14 秒 | 1.8 kHz | 0.08 秒 |
| `18_jar_tap` | ガラスの瓶を爪で叩く「こん」 | 0.20 秒 | 0.95 kHz | 0.11 秒 |
| `19_bubble_bloop` | 水の中の泡「ぽこっ」 | 0.12 秒 | 0.71 kHz | 0.07 秒 |
| `20_fizz` | 炭酸の泡がはじける「ぷちぷち」 | 0.19 秒 | 3.2 kHz | 0.14 秒 |
| `21_wood_beads` | 木のビーズが転がる「からから」 | 0.13 秒 | 1.95 kHz | 0.1 秒 |
| `22_cardboard_tap` | 段ボール箱を指で叩く「ぼこっ」 | 0.06 秒 | 0.18 kHz | 0.04 秒 |
| `23_pen_click` | ボールペンをノックする「かちっ」 | 0.06 秒 | 2.3 kHz | 0.035 秒 |
| `24_twig_snap` | 小枝を折る「ぱきっ」 | 0.05 秒 | 0.9 kHz | 0.02 秒 |
| `25_button_drop` | ボタンが机に落ちる「ころん」 | 0.14 秒 | 2.4 kHz | 0.11 秒 |
| `26_spoon_mug` | スプーンでマグカップを叩く「ちん」 | 0.28 秒 | 1.7 kHz | 0.18 秒 |
| `27_rain_umbrella` | 傘に雨粒が落ちる「ぽつ」 | 0.04 秒 | 0.7 kHz | 0.02 秒 |
| `28_paper_crinkle` | 紙をくしゃっとする「かさっ」 | 0.10 秒 | 2.5 kHz | 0.07 秒 |
| `29_soap_bubble` | シャボン玉が割れる「ぷっ」 | 0.03 秒 | 1.2 kHz | 0.01 秒 |
| `30_xylophone` | 木琴「ぽん」 | 0.30 秒 | 1.05 kHz | 0.2 秒 |

- ノイズでできた 17・20・28 は、ざらつかないよう 3〜3.5 kHz より上をなだらかに落とした。それでもほかより少しざらっとしている。
- 何度も鳴らす向き：11・13・22・24・27・29 など、0.06 秒以下のもの。たまに鳴る音向き：15・16・26・30（余韻がある）。
- 12・21・23・25 は当たりが 2〜4 回続くので、1 回鳴らすだけで「からから」と聞こえる。
- 30 個とも Unity での読み込みを確かめた。

### 7.13 発射場所が決まったときの音（2026-12-12）

F を押して発射場所が決まったとき、今までは音が鳴っていなかった（印が出るだけ）。枠を 2 つ足した。鳴らす場所は `BlockSession.TickAim`。

| 枠 | 鳴るとき | 仮の音 | 設定 |
|---|---|---|---|
| `AimPin`（120） | F を押して発射場所が決まった | `SE_ASMR_09_nail_tap` | 音量 0.6、0.05 秒あける、同時に 1 つ |
| `AimPinPowerArea`（121） | パワーアップエリアの中で発射場所が決まった（`AimPin` の代わりに鳴る） | `SE_ASMR_15_coin_tap` | 同上 |

- 音はユーザーが選ぶ。仮の音は Inspector で差し替える。
- 発射できない場所で押したときは、前のまま `UI_Error` が鳴る。
- 2026-12-15 から、マウスの左ボタンで押したときも同じ音が鳴る（F キーと左ボタンのどちらでも撃てるようにした）。

### 7.14 スキルを買って、隣のスキルが出てきたときの音（2026-12-15）

スキルツリーで買ったとき、隣のスキルが小さい所から順にふわっと出てくるようにした。1 つ出るごとに鳴らす。

| 枠 | 鳴るとき | 仮の音 | 設定 |
|---|---|---|---|
| `UI_SkillReveal`（122） | 隣のスキルが 1 つ出てきた（0.12 秒ずつずれて出る） | `SE_ASMR_10_kalimba` | 音量 0.5、0.05 秒あける、同時に 3 つ |

- 音はユーザーが選ぶ。仮の音は Inspector で差し替える。
- 買ったときの音（`UI_Purchase`・`UI_PurchaseMax`）は前のまま。

### 7.15 召喚ボスが雑魚を呼んだときの音（2026-12-16）

召喚ボス（段 10）が、3 秒ごとに周りへ雑魚を 1 体呼ぶ。呼ぶたびに鳴らす。

| 枠 | 鳴るとき | 仮の音 | 設定 |
|---|---|---|---|
| `BossSummon`（123） | 召喚ボスが雑魚を 1 体呼んだ | `SE_RegenHeal`（再生の回復と同じ音） | 音量 0.6、0.2 秒あける、同時に 2 つ |

- 音はユーザーが選ぶ。仮の音は Inspector で差し替える。3 秒ごとに鳴るので、小さく柔らかい音が合う。
- シールドボス（段 7）の光ブロックが戻ってきたときも、今はこの音を鳴らしている。別の音にするなら枠を分ける。シールドに弾かれたときは、甲羅と同じ `ArmorDeflect`。

### 7.16 もぐもぐボスがボールを食べた・吐き出したときの音（2026-12-16）

もぐもぐボス（今は保留で、段に出していない）が、口に当たったボールを食べて、2.5 秒後に下へ吐き出す。

| 枠 | 鳴るとき | 仮の音 | 設定 |
|---|---|---|---|
| `BossEat`（124） | ボールを食べた | `SE_RegenHeal`（再生の回復と同じ音） | 音量 0.6、0.2 秒あける、同時に 2 つ |
| `BossSpit`（125） | 食べたボールを吐き出した | `SE_RegenHeal` | 同じ |

- 音はユーザーが選ぶ。仮の音は Inspector で差し替える。食べるのは「ぱくっ」、吐き出すのは「ぽん」のような、短く柔らかい音が合う。

## 8. 思い出したあと（バッドの道）の BGM と、復讐のツリーの音（2026-12-21）

### BGM の候補

思い出すを選んだあと（`EndingRuntime.Remembered`）に流す、不穏で静かな曲。Web で調べた結果で、曲はまだ聴いていない（印象はタイトル・説明からの判断）。今の BGM（HoliznaCC0 の lo-fi）とのつながりを考えて、同じ作者の曲を第一候補にした。

| 候補 | 出どころ・ライセンス | ねらい |
|---|---|---|
| **HoliznaCC0 のアルバム「Gamer Soundtrack: Haunted Mansion」**<br>https://freemusicarchive.org/music/holiznacc0/gamer-soundtrack-haunted-mansion | Free Music Archive、CC0（クレジット不要）。曲目は未確認 | 今の BGM と同じ作者なので、音色のつながりを保ったまま暗くできる |
| HoliznaCC0「The Edge Of Nowhere」（アルバム A Small Town On Pluto）<br>https://freemusicarchive.org/music/holiznacc0/a-small-town-on-pluto/the-edge-of-nowhere-2 | 同上、CC0 | 題名どおりの、何もない場所の寂しさ。不穏さの強さは未確認 |
| HoliznaCC0「Three Feet Of Snow」（アルバム Depression）<br>https://freemusicarchive.org/music/holiznacc0/depression/three-feet-of-snow | 同上、CC0 | 沈んだ静けさ。アルバム名から暗い曲と推測（未確認） |
| かずち「Flutter」（OpenTracks） | OpenTracks（旧 DOVA-SYNDROME）。クレジット不要 | 静かで寂しく、少し怪しいアンビエント。説明のうえでは一番ねらいに近い。曲のページは未確認（アンビエントの一覧から探す）<br>https://opentracks.com/en/bgm/category/ambient/ |
| kinono「不穏な空気」<br>https://opentracks.com/en/bgm/detail/8913 | OpenTracks。クレジット不要 | どこか不穏で切ないピアノ。チルさを残せる |
| epb9000「Creepy Ambient Loop」<br>https://opengameart.org/content/creepy-ambient-loop | OpenGameArt、CC0 | 低い音とビブラフォン・オルゴール。復讐のツリーの音（オルゴール）とそろう。ループ用 |
| MAKOOTO「不穏ROOM」<br>https://opentracks.com/bgm/detail/9957 | OpenTracks。クレジット不要 | 静けさの中でじわじわ来る不気味さ。ループ、90bpm。少しホラー寄り |

- おすすめの組み方：アウトゲームは Holizna の暗い曲かかずち「Flutter」、段 14 のインゲームはもう少し緊張のある「不穏な空気」か「Creepy Ambient Loop」。
- ワクチン②のあと（段 14 の敵が人になる）は、音を減らす（BGM の音量を下げる、こもらせる）と空しさが出る。今の `BGMSetting` の `muffle` で作れる。
- 曲は `SO_SoundData` の `rememberTracks` に入れる（2026-12-21 に仕組みを作った）。思い出したあとは、場面によらずこの一覧からランダムに流し、場面ごとの音量と曇りは今の `bgm` の設定を使う。タイトルとバッドエンドのあとは流さない。一覧が空なら何も流さない。

### 復讐のツリーでスキルを取った音

普通のツリー（`UI_Purchase`・`UI_PurchaseMax`）とは分け、`UI_RevengeLearnAll` を足した。復讐のツリーのスキルは 1 回取ると最大なので、取ったときはいつもこれが鳴る（1 つ取ったとき用の `UI_RevengeLearn`（126）は 2026-12-21 にやめた）。音は `SoundGen/revenge_gen.py` で作り、`Assets/SE/Gen/Revenge/` に書き出す。低く暗いが、大きな音・鋭い音・電子音にはしない。

| ファイル | 中身 | 今の割り当て |
|---|---|---|
| `SE_Revenge_D_heart_only` | くぐもった心臓の音（どくん・どくん）だけ | `UI_RevengeLearnAll` |
| `SE_Revenge_E_reveal` | 低く外れたオルゴールの 1 音を、こもらせて短く | `UI_RevengeReveal` |
| `SE_Revenge_E2_reveal_heart` | 小さな心臓の音 1 拍 | 候補（`UI_RevengeReveal`） |
| `SE_Revenge_C_box` | 音程の少し外れたオルゴールが、短調で 2 音下がる | 候補 |
| `SE_Revenge_C_box_all` | 同じオルゴールが 4 音下がり、最後に低い鐘と心臓の音 | 候補 |
| `SE_Revenge_A_heart` | くぐもった心臓の音（どくん・どくん）と遠くの低い鐘 | 候補 |
| `SE_Revenge_A_heart_all` | 心臓の音が 2 回と、半音でぶつかる低い鐘 | 候補 |
| `SE_Revenge_B_bell` | 低い鐘を 1 つ。半音ずれた音をわずかに重ねる | 候補 |

スキルを取って次のノードが出てくるときの音も、普通のツリーの `UI_SkillReveal`（カリンバ）とは分け、`UI_RevengeReveal` にした（2026-12-21）。1 つ出るごとに鳴るので、続けて鳴っても耳につかないよう控えめにする。

差し替えは `SO_SoundData` の `UI_RevengeLearnAll`・`UI_RevengeReveal` の項目で行う。

### BGM の音量

`SO_SoundData` の曲ごとの音量（`bgmTracks`・`rememberTracks` の `volume`）と、場面ごとの音量（`bgm` の `volume`）は、1.5 まで上げられる（2026-12-21）。AudioSource の音量は 1 で頭打ちなので、BGM の音源には 2.25 で割った音量を渡し、`BgmGain`（音源の後ろの増幅）で 2.25 倍に戻している。上げすぎると音が割れるので、元の曲が大きいときは 1 以下で使う。
