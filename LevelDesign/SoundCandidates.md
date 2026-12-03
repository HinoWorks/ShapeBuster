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
