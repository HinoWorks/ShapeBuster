# BALL x PIT 調査メモ（ボール・進化・パッシブ）

- 調べた日：2026-11-20
- 対象：BALL x PIT（開発 Kenny Sun and Friends、発売 Devolver Digital、2025-10-15 発売）
- 主な出典
  - Steam ストアページ：https://store.steampowered.com/app/2062430/BALL_x_PIT/ （発売日・開発元・「60 種以上のボール」「70 以上の建物」）
  - Bloxodes BALL x PIT wiki（ファンサイト）
    - ボール：https://bloxodes.com/wiki/ball-x-pit/special-balls （基本 21 種＋進化 69 種＝90 種）
    - パッシブ：https://bloxodes.com/wiki/ball-x-pit/passives （基本 54 種）
    - キャラクター：https://bloxodes.com/wiki/ball-x-pit/characters （23 人）
    - 建物：https://bloxodes.com/wiki/ball-x-pit/buildings （78 棟）
    - 全体：https://bloxodes.com/wiki/ball-x-pit
  - Common Sense Gamer（パッシブ進化）：https://commonsensegamer.com/ball-x-pit-all-passive-evolutions-combinations/
  - Nerdschalk（進化レシピの照合用）：https://nerdschalk.com/ball-x-pit-all-combinations-list/
  - Deltia's Gaming（Fission／Fusion／Evolution の説明）：https://deltiasgaming.com/?p=381498 （検索結果の要約のみ。本文は取得できなかった）
- 注意
  - 公式の一覧は見つからなかった。数値と効果はファンサイトの記載を要約したもので、ゲーム内の表記とずれている可能性がある。
  - 発売後に Regal・Shadow・Naturalist の各アップデートと有料 DLC「Risen Ballbylon」でボール・パッシブ・キャラクターが増えている。下の一覧がどの版のものかは確かめていない（Steam の「60 種以上」より Bloxodes の 90 種が多いので、アップデート分を含んでいると思われるが未確認）。
  - 数値はバージョンで変わる。ここでの数値は「どのくらいの強さの設計か」の目安として見る。
  - 出典どうしで食い違うもの、1 つの出典でしか確かめられなかったものには「※」を付けた。

### 用語
- **ラン中の育成**：敵が落とす経験値の宝石でレベルが上がる。レベルアップごとに「新しいボールを足す／持っているボールを強化する／パッシブを取る」から選ぶ。ボールとパッシブは Lv3 まで上がる。
- **Fusion Reactor（融合炉）**：ラン中に敵が落とすレアなアイテム。拾うと次の 3 つから選ぶ（Deltia's Gaming など）。
  - Fission：持っているボールかパッシブのどれかがランダムに 1 段上がる。
  - Fusion：Lv3 のボール 2 つを 1 枠にまとめる（両方の効果を持つ）。まとめたボールは再び融合には使えない。
  - Evolution：決まった組み合わせの Lv3 ボール（またはパッシブ）を、新しいボールに進化させる。
- **ベビーボール**：特殊効果のない小さな通常弾。キャラクターやパッシブで数が増える。ShapeBuster の通常ボールに当たる。

## 1. ボールの一覧（基本の特殊ボール 21 種）

種類の略：ダ＝直接ダメージ、状＝状態異常（継続ダメージ・行動阻害）、範＝範囲、召＝ボールや味方を生む、回＝自機の回復、特＝軌道・挙動の変化

| 名前 | 効果の要約 | 種類 | ShapeBuster の似たもの |
|---|---|---|---|
| Bleed（出血） | 当てると出血 2 スタック（最大 8）。出血中の敵はボールに当たるたびスタック数ぶんの追加ダメージ | 状 | なし |
| Brood Mother | 当てるたび 25% でベビーボールを産む | 召 | なし（`BallCopies` は発射時の複製で別物） |
| Burn（火傷） | 当てると火傷 1 スタック（最大 3、3 秒）。毎秒スタックごとに 4〜8 ダメージ | 状 | ポイズン（継続ダメージという点だけ） |
| Cell | 当たると自分の分身に分裂する（2 回まで） | 召 | なし |
| Charm（魅了） | 4% で敵を 5 秒魅了し、味方として戦わせる | 状 | なし |
| Dark | 3 倍のダメージを与えて自分は消える。3 秒後に再使用 | ダ | なし |
| Earthquake | 当たったマスを中心に 3×3 マスへ 5〜13 ダメージ | 範 | ボム（周囲を巻き込む） |
| Egg Sac | 当たると弾けてベビーボールを 2〜4 個出す。3 秒のクールダウン | 召 | なし |
| Flesh | 最初は半分のダメージ。跳ね返るたび速さ +25% | 特 | なし（加速帯が近い） |
| Freeze（凍結） | 4% で 5 秒凍らせる。凍った敵は受けるダメージ +25% | 状 | なし |
| Ghost | 敵を貫通する | 特 | ヘビー（貫通する点） |
| Iron | ダメージ 2 倍、速さ 40% 減 | ダ | ヘビー（遅くて強い） |
| Laser（横） | 当たった敵と同じ段の全員に 9〜18 ダメージ | 範 | 横レーザー（`LaserRow`） |
| Laser（縦） | 当たった敵と同じ列の全員に 9〜18 ダメージ | 範 | 縦レーザー（`Laser`） |
| Light | 当てた敵を 3 秒盲目にする（攻撃が 50% で外れる） | 状 | なし |
| Lightning | 近くの敵 3 体までに 1〜20 ダメージ | 範 | なし |
| Stone | 最初は 300% のダメージ。敵に当たるたび 40% 減る（最低 50%） | ダ | なし |
| Poison（毒） | 毒 1 スタック（最大 5、6 秒）。毎秒スタックごとに 1〜4 ダメージ | 状 | ポイズン（ShapeBuster は沼を残す方式） |
| Time | 当たると 20 秒残る罠になり、中の敵を止める | 状・範 | なし（毒沼が「場に残る」点で近い） |
| Vampire | 当てるたび 4.5% で自機の HP を 1 回復 | 回 | なし |
| Wind | 敵を貫通し、5 秒 30% 遅くする。ダメージは 25% 減 | 状・特 | なし（減速帯はボール側の仕組み） |

ShapeBuster にあって BALL x PIT の基本ボールにないもの：オービット（周りを回る玉）、クロス（斜め 2 本のレーザー）、タレット、オートビーム。BALL x PIT では、タレットはパッシブ、斜めのレーザーは進化ボール（X Ray）にあたる。

## 2. 進化・合成の一覧（進化ボール 69 種）

材料の「A or B」はどちらか一方でよい。数値は Bloxodes の記載。

| 材料 | できるボール | 効果 |
|---|---|---|
| Inferno + Storm | Armageddon | 当たると 5 秒間メテオが降り、半径 3 マスに毎秒 30〜50 |
| Iron + (Ghost or Dark) | Assassin | 敵の前面は抜けるが背面では止まる。背後からの攻撃は +30% |
| Dark + Burn | Banished Flame | 闇の炎（最大 6、2 秒）。毎秒 1〜30、切れるときに 1〜100 |
| Phantom + Wraith | Banshee | 発射時に場の敵全員を呪う。呪われた敵は 6 回当たると 150〜300 |
| Charm + (Bleed or Burn) | Berserk | 30% で 6 秒狂暴化。狂暴化した敵は隣の敵に毎秒 15〜24 |
| Sun + (Dark or Time) | Black Hole | 最初に当たったボス以外の敵を即死させて消える。7 秒のクールダウン |
| Freeze + (Wind or Lightning) | Blizzard | 半径 2 マスを 0.8 秒凍らせ、1〜50 |
| Burn + Iron | Bomb | 当たると周囲に 150〜300 の爆発。3 秒のクールダウン |
| (Stone or Poison) + Burn | Brimstone | 毎秒、半径 2 マスに火傷と毒を 1 ずつ（最大 4） |
| Stone + Egg Sac | Catapult | 1.5 秒ごとに石のベビーボールを 3〜5 個撃つ（当たると壊れる） |
| Earthquake + Iron | Drill | 場の奥に着くまで貫通し、+50% |
| Burn + Wind + Freeze + Earthquake | Elemental | 当たると近くの敵に火傷・減速・凍結のどれかをランダムに付ける |
| Time + Wind | Erosion | 貫通。敵の現在 HP の 3% を追加ダメージ |
| Burn + Egg Sac | Fireworks | 弾けて花火 3〜6 発がランダムな敵に 20〜30＋火傷 |
| Lightning + Light | Flash | 当てたあと画面の敵全員に 1〜3、2 秒盲目 |
| Brood Mother + Flesh | Flesh Mound | 1 秒ごとにランダムな向きへ肉のベビーボールを出す |
| Light + Dark | Flicker | 1.4 秒ごとに画面の敵全員に 1〜7 |
| Freeze + (Laser 横 or 縦) | Freeze Ray | 当たると光線を撃ち、通った敵に 20〜50。10% で 10 秒凍結 |
| Burn + Freeze | Frozen Flame | 凍炎（最大 4、20 秒）。毎秒 8〜12、受けるダメージ +25% |
| Freeze + (Earthquake or Stone) | Glacier | 氷のトゲを出す。触れた敵に 15〜30 と 2 秒凍結 |
| Bleed + Ghost | Heart Swallower | 40% で HP を 1 奪い、敵の攻撃力 -20%（敵ごとに 1 回） |
| Bleed + (Iron or Flesh) | Hemorrhage | 出血 3。出血 12 以上の敵はスタックを全部使って現在 HP の 20% |
| Laser 横 + Laser 縦 | Holy Laser | 同じ段と列の全員に 24〜36 |
| Charm + Dark | Incubus | 4% で 9 秒魅了。魅了した敵が周りを呪う（5 回で 100〜200） |
| Burn + (Wind or Time) | Inferno | 毎秒、半径 2 マスに火傷 1（6 秒、毎秒 3〜7） |
| Stone + Earthquake | Landslide | 当たると土砂崩れを起こして消える。5 秒、半径 2 マスに毎秒 20〜30 |
| Light + (Laser 横 or 縦) | Laser Beam | 当たると光線を撃ち 30〜42、8 秒盲目 |
| (Laser 横 or 縦) + Steel | Laser Cutter | 前方へ常にレーザーを出し、毎秒 100〜150 |
| Brood Mother + Bleed | Leech | 当てた敵にヒルを付け、毎秒出血 2（最大 24） |
| Lightning + Brood Mother | Lightning Bug | 当たると雷の虫を出し、近くの 3 体に 1〜80 |
| Lightning + Iron | Lightning Rod ※ | 敵に避雷針を刺し、3 秒ごとに近くの 8 体まで 1〜30（※この組み合わせを載せていない出典がある） |
| Charm + (Light, Lightning or Time) | Lovestruck | 20 秒の恋わずらい。敵の攻撃の 50% で自機が 5 回復 |
| Brood Mother + Cell | Maggot | 敵にウジを付け、その敵が死ぬとベビーボール 1〜2 個 |
| Burn + Earthquake | Magma | 溶岩の塊を残す。入った敵に 15〜30＋火傷 |
| Vampire + Brood Mother | Mosquito King | 当てるたび蚊を出し、ランダムな敵に 80〜120。蚊が倒すと HP 1 回復 |
| Mosquito King + Mosquito Swarm | Mosquito Kingdom | 当てるたび蚊 1〜2 匹（100〜150）。蚊が倒すと HP 2 回復 |
| Vampire + Egg Sac | Mosquito Swarm | 弾けて蚊 3〜6 匹（80〜120） |
| Vampire Lord + Spider Queen + Mosquito King | Nosferatu | 跳ね返るたびコウモリを出す（132〜176）。コウモリは Vampire Lord になる |
| Wind + (Poison or Dark) | Noxious | 貫通し、半径 2 マスの敵に毒 3 |
| Bomb + Poison | Nuclear Bomb | 300〜500 の爆発＋消えない放射線（最大 5、1 つにつき被ダメ +10%） |
| Cell + Flesh | Offspring | 当たると分身に分裂（4 回まで） |
| Earthquake + Cell | Overgrowth | 当てるとスタック。3 つで 3×3 マスに 150〜200 |
| Stone + Flesh | Petrify | 発射時、射線上の敵を 1.5 秒石にして 50〜120 |
| Dark + Ghost | Phantom | 呪いを付ける。呪われた敵は 5 回当たると 100〜200 |
| (Laser 横 or 縦) + (Poison or Cell) | Radiation Beam | 当たると光線 24〜48＋放射線（最大 5、15 秒、被ダメ +10%/スタック） |
| Soul Sucker + Heart Swallower | Reaper | 10% で当てた敵を即死させ、自機 5 回復 |
| Bleed + Dark | Sacrifice | 出血 4（最大 15）と呪い（5 回で 50〜100） |
| (Earthquake or Stone) + Wind | Sandstorm | 貫通。周りの嵐が毎秒 10〜20、3 秒盲目 |
| Incubus + Succubus | Satan | 場にいる間、敵に毎秒火傷を付け、狂暴化させる |
| Iron + Egg Sac | Shotgun | 壁に当たると鉄のベビーボール 3〜7 個を 200% の速さで撃つ |
| Shotgun + Assassin | Sniper | 貫通。壁に当たると貫通するベビーボール 3〜7 個を撃つ |
| Vampire + Ghost | Soul Sucker | 貫通。30% で HP を 1 奪い、敵の攻撃力 -20% |
| Brood Mother + Egg Sac | Spider Queen | 当てるたび 25% で Egg Sac を産む |
| Iron + Stone | Steel | 2 倍のダメージ・50% 遅い。当てるたび +10%（最大 300%） |
| Lightning + Wind | Storm | 毎秒、近くの敵に雷 1〜40 |
| Charm + Vampire | Succubus | 4% で 9 秒魅了。魅了した敵に当てると 1 回復 |
| Burn + Light | Sun | 画面の敵全員を盲目にし、毎秒火傷 1（最大 5） |
| Poison + Earthquake | Swamp | タールの塊を残す。入った敵に 15〜30、7 秒 50% 減速、毒 |
| Time + Bomb | Time Bomb | 数秒ごとに爆弾を投げ、少し後に 80〜120 の爆発 |
| Time + Freeze | Timestop | 5 秒すべてを止め、敵に当たると消える。30 秒のクールダウン |
| Radiation Beam + Flesh | Tumor | ボス以外の敵は腫瘍が付いて 40 秒後に死ぬ |
| Vampire + (Bleed or Dark) | Vampire Lord | 出血 3。出血 10 以上の敵からスタックを使って 1 回復 |
| Poison + Freeze | Venom | 毒液（最大 8）。毎秒 3〜6、減速 |
| Poison + (Bleed, Ghost or Cell) | Virus | 病気（最大 8、6 秒）。毎秒 15% で近くの敵にうつる |
| Egg Sac + Cell | Voluptuous Egg Sac | 弾けて Egg Sac を 2〜3 個出す |
| Time + Light | Warp | 当てるたびランダムな場所へワープし、5% 速くなる |
| Freeze + Ghost | Wraith | 通り抜けた敵を 0.8 秒凍らせる |
| Holy Laser + Laser Beam | X Ray | X 字のレーザーで 50〜75＋放射線 |
| Vampire + Flesh | Zombie | 敵を感染させ、死んだとき 40% で味方のゾンビにする |

ShapeBuster との対応（参考）：Bomb→ボム、Holy Laser→縦＋横レーザー、X Ray→クロス（斜めの 2 本）、Swamp／Magma→ポイズンの沼、Drill→ヘビー、Laser Cutter→オートビーム（常に撃つ点）。

## 3. パッシブ・アイテムの一覧

### 3-1. 基本パッシブ（54 種、Bloxodes）

系統の略：攻＝ダメージ、会＝クリティカル、軌＝ボールの速さ・軌道、子＝ベビーボール、召＝味方・設置物、防＝自機の防御・回復、経＝経験値・資源、状＝状態異常との組み合わせ

| 名前 | 効果 | 系統 |
|---|---|---|
| Archer's Effigy | 7〜12 段ごとに石の弓兵（HP 160、ボールは当たらない）が出て、矢で 10〜20 | 召 |
| Artificial Heart | 味方の HP +100%（味方を出すパッシブが必要） | 召 |
| Baby Rattle | ベビーボール 1.5 倍、ただし狙いがぶれる | 子 |
| Bandage Roll | 回復するたびベビーボールを 1〜2 個撃つ | 子・防 |
| Bottled Tornado | 特殊ボールを受け止めるとベビーボール 1〜3 個をランダムに撃つ | 子 |
| Breastplate | 受けるダメージ -10% | 防 |
| Crown of Thorns | 近くで攻撃されると、近い敵 2 体を倒す | 防 |
| Cursed Elixir | 毒を受けた敵は倒れると 10% で HP 240 のゾンビ（味方）になる（毒ボールが必要） | 状・召 |
| Deadeye's Amulet | クリティカルに 10〜15 の追加ダメージ | 会 |
| Diamond Hilted Dagger | 敵の正面に当てるとクリティカル率 20% | 会 |
| Dynamite | 5〜10 段ごとにダイナマイト持ちの敵が出る。倒すと周りに 200〜500 | 攻・範 |
| Emerald Hilted Dagger | 敵の右側に当てるとクリティカル率 20% | 会 |
| Ethereal Cloak | 場の奥に着くまで貫通し、+25% | 軌・攻 |
| Everflowing Goblet | 最大 HP を超えて回復できる（20% の効率） | 防 |
| Eye of the Beholder | 10% で敵の攻撃を避ける | 防 |
| Fleet Feet | 移動速度 +10%、撃ちながらでも全速で動ける | 自機 |
| Frozen Spike | 凍った敵が冷気を出し、周りに 10〜20（凍結ボールが必要） | 状 |
| Gemspring | 7〜11 段ごとに、当てるほど経験値の宝石を落とす「泉」が出る | 経 |
| Ghostly Corset | 貫通し、敵の側面に当てると +20% | 軌・攻 |
| Ghostly Shield | ボールが味方を通り抜け、味方を 2 回復（味方を出すパッシブが必要） | 召 |
| Golden Bull | 7〜11 段ごとに HP 400 の牛が出る。毎分 10 ゴールド、前進して敵を止める | 召・経 |
| Hand Fan | 自機と同じ列の敵を 50% 減速 | 状 |
| Hand Mirror | 50% で敵の弾を跳ね返す（20〜40） | 防 |
| Healer's Effigy | 7〜12 段ごとに石の治療師（HP 100）。毎分 10 回復 | 召・防 |
| Hourglass | 最初は 150%、跳ね返るたび 30% 減る（最低 50%） | 攻 |
| Iron Onesie | 場のベビーボール 1 個につき +0.5% | 子・攻 |
| Kiss of Death | 魅了が切れた敵は 10% で死ぬ（魅了ボールが必要） | 状 |
| Lover's Quiver | 40% で敵の弾が回復 1 に変わる | 防 |
| Magic Staff | 範囲ダメージ（Earthquake・Laser・Lightning）+20% | 攻・範 |
| Magnet | アイテムを拾う範囲とボールを受け止める範囲 +1 マス | 経 |
| Midnight Oil | 燃えている敵に当てたボールが燃え、次の一撃に 10〜20（火傷ボールが必要） | 状 |
| Platinum Dumbbell | 奥の壁に着くまで +12% | 攻 |
| Pressure Valve | 倒した敵が爆発し、隣の敵に 20〜30 | 攻・範 |
| Protective Charm | 次のダメージを 1 回防ぐ盾。60 秒で戻る | 防 |
| Radiant Feather | 発射速度 +20%、ただし撃つと自機が押し戻される | 軌 |
| Reacher's Spear | 自機と同じ列の敵にクリティカル率 20% | 会 |
| Rubber Headband | 最初は 70% の速さ、跳ね返るたび +20%（最大 200%） | 軌 |
| Ruby Hilted Dagger | 敵の背後に当てるとクリティカル率 15% | 会 |
| Sapphire Hilted Dagger | 敵の左側に当てるとクリティカル率 30% | 会 |
| Shortbow | 発射の間隔 +15%（速く撃てる） | 軌 |
| Silver Blindfold | 盲目の敵にクリティカル率 20% | 会・状 |
| Silver Bullet | 壁に当たるまで +20% | 攻 |
| Slingshot | 宝石を拾うと 25% でベビーボールを撃つ | 子・経 |
| Spiked Collar | 初めて敵の近接範囲に入ったとき 30〜50 | 防 |
| Stone Effigy | 7〜12 段ごとに石の兵士（HP 200）。前進して敵を止める | 召 |
| Sword Breaker | ダメージ -40%、場の敵 1 体につき +1% | 攻 |
| Traitor's Cowl | ボールが石の味方に当たるようになり、当たるたび自機 2 回復 | 召・防 |
| Turret | 浮かぶタレットが 2 秒ごとに敵へベビーボールを撃つ | 召 |
| Upturned Hatchet | 奥に着くまで -20%、着いたあと +80% | 攻 |
| Vampiric Sword | 倒すたび 5 回復、撃つたび HP 2 を使う | 防 |
| Voodoo Doll | 呪われた敵は 10% で死ぬ（呪いのボールが必要） | 状 |
| Wagon Wheel | 壁で跳ね返るたび、次の一撃 +30% | 攻・軌 |
| War Horn | ベビーボールのダメージ +20% | 子 |
| Wretched Onion | 2 マス以内の敵に毎秒 6〜12 | 範 |

ShapeBuster との対応（参考）：Turret→タレット、Magnet→回収範囲（`PickupRange`・`BlockMagnet`）、Shortbow→発射間隔（`ShotInterval`）、短剣類→クリティカル率（`BallCritRate`）、Magic Staff→範囲の拡大（`MilestoneBonus.Area`）、Gemspring／Golden Bull→宝箱、Dynamite→膨張ブロック（爆発する敵）。ShapeBuster の「無傷のブロックに強い」（`FirstAttackRate`）と「残り 25% 以下に強い」（`LastAttackRate`）は、BALL x PIT の「壁に当たるまで強い」（Silver Bullet）とは条件の付け方が違う。

### 3-2. パッシブの進化（8 種、Common Sense Gamer）

| 材料 | できるパッシブ | 効果 |
|---|---|---|
| Baby Rattle + War Horn | Cornucopia | ベビーボールを作るとき、0〜1 個おまけで出ることがある |
| 4 本の短剣（Diamond・Emerald・Ruby・Sapphire） | Deadeye's Cross | クリティカル率が 60% になる |
| Reacher's Spear + Deadeye's Amulet | Gracious Impaler | クリティカルが 5% で敵を即死させる |
| Breastplate + Wretched Onion | Odiferous Shell | 触れた敵が 50% で即死 |
| Ethereal Cloak + Ghostly Corset | Phantom Regalia | 奥の壁に着くまで貫通し、通った敵それぞれに +50% |
| Everflowing Goblet + Vampiric Sword | Soul Reaver | 倒すたび 1 回復。最大 HP を超える回復は 30% の効率 |
| Crown of Thorns + Spiked Collar | Tormentor's Mask | 敵が初めて自機に気づいたとき 10% で即死 |
| Fleet Feet + Radiant Feather | Wings of the Anointed | ボールの速さ +40%、移動速度 +20%、床の罠が効かない |

※ Bloxodes には上の 8 種のほかに「Deadeye's Impaler（Deadeye's Cross + Gracious Impaler、クリティカルがボス以外を即死）」と「Grotesque Artillery（Turret + Hand Fan、8 秒ごとにランダムな Lv1 特殊ボールを撃つ回転タレット）」が載っている。Common Sense Gamer の一覧にはなく、未確認。
※ Nerdschalk はパッシブ進化の効果を別の内容で書いており（例：Cornucopia が「スタミナ回復」）、信用しなかった。

## 4. その他の強化の仕組み

### キャラクター（23 人、Bloxodes）
最初は The Warrior だけが使える。ほかは拠点に家を建てると使えるようになる。キャラクターは遊ぶと経験値がたまる。Matchmaker（建物）で 2 人目を一緒に連れていける。キャラクターごとに最初のボールと、遊び方そのものを変える特性がある。

| キャラクター | 最初のボール | 特性 |
|---|---|---|
| The Warrior | Bleed | 特性なし |
| The Itchy Finger | Burn | 狙いはぶれるが 2 倍の速さで撃ち、撃ちながら全速で動ける |
| The Repentant | Freeze | 跳ね返るたび +5%。奥の壁に当たると、敵を通り抜けながら戻ってくる |
| The Cohabitants | Brood Mother | 撃つたび鏡写しの分身が出る。どちらも半分のダメージ |
| The Cogitator | Laser（縦） | レベルアップの選択・融合・進化を自動で選ぶ |
| The Embedded | Poison | 壁に当たるまで貫通する |
| The Shade | Dark | 敵の陣地の奥から撃つ。クリティカル率 10% |
| The Shieldbearer | Iron | 盾でボールを跳ね返す。盾で跳ね返すたび +100% |
| The Spendthrift | Vampire | 持っているボールを全部、扇形に一度に撃つ |
| The Juggler | Lightning | 指定した場所へボールを放り投げ、着地してから跳ね始める |
| The Empty Nester | Ghost | ベビーボールなし。1 回で特殊ボールを何個も撃つ |
| The Flagellant | Egg Sac | ボールが画面の下の端でも跳ね返る |
| The Makeshift Sisyphus | Earthquake | 直接のダメージは 0、範囲と状態異常のダメージが 4 倍。ベビーボールなし |
| The Physicist | Light | 重力でボールが奥へ引かれる |
| The Tactician | Iron | ターン制になる |
| The Radical | Wind | ランを全自動で遊ぶ（移動・発射・選択） |
| The Falconer | Lightning | 画面の両側の 2 羽の鷹がボールを撃つ |
| The Carouser | Charm | 戻ってきたボールがしばらく自機の周りを回る |
| The Tunneller | Earthquake | ボールが画面の上と下の端をつながったように抜ける |
| The Tiptoer | Laser（横） | ボス以外に見つからないが、HP がかなり少ない |
| The Hoary Hoarder | なし | ボールの枠が 2 つだけ、残りは全部パッシブの枠 |
| The Ballbearer | Stone | ボールの枠が 2 倍、パッシブの枠なし |
| The False Messiah | Bleed | Twitch 配信中、視聴者の投票で選択やイベントが決まる |

※ games.gg のキャラクター一覧には「The Pitling」「Iron Fool」「Lantern Knight」など、ほかの出典にない名前が混ざっていたので使わなかった。

### 拠点 New Ballbylon（建物 78 棟、Bloxodes）
- **経済（11）**：資源を作る。多くはキャラクターを割り当て、時間で動く。畑・製材所・石切り場は隣の資源マスから集める。収穫ではキャラクターが建物や資源マスの間を跳ね回って集めるので、建物を近くに置くほど効率が上がる。Worker's Guild は、ゲームを閉じている間も最大 24 時間ぶん（効率は下がる）資源を集める。Market はゴールドを別の資源に替える。
- **戦い（46）**：全キャラクターの能力値を上げる。能力値の基礎点を足す建物、上限なしで 1 ずつ上げられる建物、能力値の伸び方を上げる建物、ステージを突破するたび大きくなるトロフィー、その他（戦闘中 1 回復活、経験値増加、ボールの枠 +1 など）がある。
- **住居（21）**：建てるとキャラクターが使えるようになり、そのキャラクターのレベルに応じてボーナスが付く。
- **融合に関わる建物**：Candle Maker（融合炉で無料の強化が最低 2 回）、Evolution Chamber（新しいボールが Lv2 から始まる）、Relic Collector（新しいパッシブが Lv2 から始まる）。
- 建物の設計図は、決まったステージで敵やボスが落とす。
- Shadow アップデートで追加された Guildhall は、選んだキャラクター強化を引き直せる（検索結果の要約による。※ 本文は未確認）。

## 5. ShapeBuster に活かせそうなもの

| # | 何を | なぜ合うか | 乗せられそうな既存の仕組み | 手間 |
|---|---|---|---|---|
| 1 | **2 種のボールの進化**（例：縦＋横レーザー → 十字レーザー（Holy Laser）、ボム＋ポイズン → 毒の爆発（Nuclear Bomb）、ヘビー＋ボム → 掘り進むボール（Drill）） | 持っているボールの組み合わせに目標ができ、スキルツリーを伸ばす理由になる。放置育成の「次の解放」を作りやすい | スキルツリーの解放ノード（両方のボールが一定レベルで解放）。`BlockBallKind` に種類を足し、処理は既存のレーザー・爆発・沼の関数を組み合わせる | 大 |
| 2 | **跳ね返るほど強くなる**（Wagon Wheel・Repentant・Flesh・Rubber Headband） | 壁の加速帯・減速帯やボスの形（斜面・王冠のトゲ）と組み合わさり、ボールを眺める楽しさが増す。操作がいらないのでチルな雰囲気を壊さない | `SkillTreeBonus.StrikeScale` に倍率を 1 つ足す。ボールに跳ね返り回数を持たせる | 小 |
| 3 | **倒したゾンビが爆ぜて隣にダメージ**（Pressure Valve） | 下りてくる列が連鎖で崩れる気持ちよさがある。膨張ブロックの爆発とも話がつながる | ブロックが倒れたときの処理（資源を落とす所）で、隣のマスへ `Hit` を呼ぶ。スキルツリーの新しい能力値 | 小〜中 |
| 4 | **凍結**（Freeze・Timestop。凍った敵は被ダメ増、または列の下降が一時止まる） | 「ゾンビが凍って止まる」は見た目がわかりやすく、あせらせない方向の強化なのでチルな雰囲気に合う | ポイズンの沼と同じく「当たったときの確率」（`ProcChance`）で発動。下降の一時停止は `BlockRowEmitter` 側 | 中 |
| 5 | **状態異常の重ねがけ**（Burn／Bleed のスタック、Frozen Flame の被ダメ増） | 今の毒は沼を置く方式なので、「当てるほど溜まる」の型を足すと、ボールの数が多いほど強い放置向けの伸び方になる | `BlockPiece` にスタック数とタイマーを持たせる。ポイズンの持続時間（`MilestoneBonus.PoisonDuration`）と同じ集計の仕方 | 中 |
| 6 | **子ボール（一時的なボール）**（Brood Mother・Egg Sac・Shotgun） | 画面がボールでにぎやかになり、眺めて楽しい。発射回数の上限を増やさずに手数だけ増やせる | `BallCopies` の複製の仕組みに「時間で消える／当たったら消える」小さいボールを足す。タレットの弾の処理も使える | 中 |
| 7 | **特別な敵を時々出す**（Dynamite：倒すと周りを吹き飛ばす敵、Gemspring：当てるほど資源を落とす泉） | ゾンビの列に「当てに行きたい的」ができる。資源のドロップが増えるので育成ループにも効く | 宝箱ブロック（`IsChest`）とステージの出現比率（`SO_StageData` の weight 系）に種類を足す | 中 |
| 8 | **倒したゾンビが少しの間、味方になる**（Zombie・Cursed Elixir・Charm） | ゾンビのテーマにそのまま合う。味方ゾンビが隣のゾンビをかじる見た目はコミカル | タレットのように一定時間ダメージを出す設置物として作る。`BlockPiece` を味方側に置く仕組みは新しく要る | 大 |
| 9 | **ゲームを閉じている間の資源収集**（Worker's Guild：最大 24 時間、効率は下がる） | 放置育成の定番で、戻ってくる理由になる。今の ShapeBuster には見当たらない | `SaveLoader` に最後に遊んだ時刻を保存し、OutGame に入ったときに資源を渡す。上限時間と効率はマイルストーンで伸ばす | 中 |
| 10 | **ラン開始時のレベルの底上げ**（Evolution Chamber・Relic Collector：新しいボールやパッシブが Lv2 から始まる） | 繰り返しのランで序盤の退屈を減らす。「次のラン開始から効く」型として作りやすい | `MilestoneBonus` の「次のラン開始時に反映」の枠 | 小 |

補足
- BALL x PIT は「自機の HP」と「敵の攻撃」があるので、回復・吸血・防御のパッシブ（Vampire、Breastplate など）は ShapeBuster にはそのまま移せない。ShapeBuster では「列が下まで来る前に倒す」が負け筋なので、同じ役は「下降を遅らせる・押し戻す」に置き換えて考える。
- 即死系（Black Hole・Reaper・Odiferous Shell）は、段が進むほどブロックの HP が伸びる ShapeBuster では、効き方が HP によらないので強すぎる（ボスを除いても雑魚処理がほぼ終わってしまう）。入れるならボス以外・確率低め・クールダウン付きにする。
