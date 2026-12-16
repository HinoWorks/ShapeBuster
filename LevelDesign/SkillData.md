# スキルのデータの管理（2026-11-25 時点）

スキルツリーのスキルを、どのシートでどう決めているかをまとめる。シートはマスターデータのスプレッドシート（`DataBase` の SheetID のもの）。Unity で `DataBase` の「スプレッドシート読み込み」を押すと、`Assets/Resources/SO/SO_SkillTreeData.asset` に入る。

## 1. シートの分け方

| シート | 1 行の単位 | 決めること |
|---|---|---|
| **SkillBase** | 1 スキル | 効果（対象・種類・1 Lv あたりの量・表示の単位）とアイコン |
| **SkillCost** | 1 スキル | 払う資源（1 つ）と、段ごとの値段。**上限レベルもここで決まる** |
| **Locale** | 1 文言 | スキルの名前 `skill.{id}.name` と説明 `skill.{id}.desc`（日本語・英語） |

スキルツリーの上の位置とつながりは、シートではなく `Assets/Prefab/UI/OutGame/SkillTree/UI_SkillTree.prefab` のノードの並びで決まる（下の 4 章）。

### SkillBase の列

`baseSkillIndex`・`skillName`・`icon`・`unit`・`paramTarget`・`targetIndex`・`paramStat`・`deltaValue`・`[JP]skillName`・`[JP]description`

- `maxLevel` の列は 2026-11-25 に消した。シートに戻しても読み込みでは使わない。
- `paramStat` の種類は `Assets/Script/SO/SO_SkillTreeData.cs` の `SkillParamStat` を参照。
- 説明 `skill.{id}.desc` の `[A]` には、1 Lv あたりの量（`deltaValue` を `unit` で書いたもの）が入る。合計ではないので、「[A] 増える」「[A]ずつ縮む」のように 1 Lv 分として読める文にする。合計は詳細の「今 → 次」の欄に出る（`UI_SkillTreeDetail`）。

### SkillCost の列

NODE_BUSTER のシート（Node Buster の全スキルの値段をまとめたもの）と同じ形にした。

| 列 | 中身 | 読み込みで使うか |
|---|---|---|
| `skillTreeIndex` | スキルの ID。SkillBase の `baseSkillIndex` と同じ | 使う |
| `[JP] title` | 見るための名前 | 使わない |
| `resource` | 払う資源。`AA`〜`FF` のどれか 1 つ | 使う |
| `costTotal` | 全段の合計（`=SUM(E2:2)` の式） | 使わない |
| `Lv1`, `Lv2`, … | 段ごとの値段 | 使う |

- **上限レベル ＝ 値段の入っている最後の段。** `maxLevel` の列は持たない（2026-11-25 に消した）。
- 値段は `Lv1` から左へ詰めて書く。途中の段を空けると、その段は買えない（読み込みで警告が出る）。
- 段を増やすときは、見出しの右に `Lv11`, `Lv12`… と足すだけでよい。読み込みは `Lv` + 数字の見出しをすべて拾う。
- 1 つの段で 2 種類の資源を払う形はない。1 スキルの段は、すべて同じ資源で払う。

## 2. 読み込みの流れ

`Assets/Script/Common/DataBase.cs` の `DataLoad_SkillTreeData`：

1. SkillBase を読み、`SkillTreeBase[]` にする（アイコン列が空のスキルは、今のアセットのアイコンを残す）。
2. SkillCost を読み、`SO_SkillTreeData.UnitsFromCostSheet` で **段ごとの `SkillTreeUnit`** に広げる（1 スキル 5 段なら 5 個）。各段には、選んだ資源の `cost_XX` だけに値段が入る。
3. 段ごとのデータの最大の段を、`SkillTreeBase.maxLevel` に入れる（`ApplyLimitsFromUnits`）。段がないスキルは 1。
4. SkillBase にない ID の段を捨てる（`DropOrphanUnits`）。

- ゲームの中のデータの形（`SkillTreeUnit` に `cost_AA`〜`cost_FF`）は前と同じ。変えたのはシートの形と読み込みだけ。
- gviz は、無いシート名を頼むと先頭のシート（Stage）を返す。なので SkillCost の有無は見出し（`skillTreeIndex` と `resource`）で見分ける。SkillCost が無いときだけ、古い SkillTreeUnit シート（段ごとに 1 行、`cost_AA`〜`cost_FF`）を読む。

## 3. 今の中身

93 スキル・429 段（2026-11-30 に自動回収機とパワーアップエリアを 2 スキルずつ、加速帯の威力とふわふわの収量を、2026-12-01 に細胞の収量を足した。`LevelDesign/README.md` の記録を参照）。下の 3 つの表は 2026-11-25 の時点のもので、今の数とは違う。資源ごとの今の数（2026-12-14、SO から）：AA 32 個・308,591、BB 19 個・70,196、CC 15 個・40,371、DD 7 個・301、EE 9 個・20,151、FF 11 個・12。

| 資源 | スキル数 | 全段の合計 |
|---|---|---|
| AA | 60 | 3,250,261 |
| BB | 9 | 946,695 |
| CC | 10 | 1,030,378 |
| FF | 7 | 7 |
| DD・EE | 0 | 0 |

| 上限レベル | 1 | 2 | 3 | 4 | 5 | 6 | 10 |
|---|---|---|---|---|---|---|---|
| スキル数 | 34 | 3 | 10 | 4 | 19 | 3 | 13 |

**FF（ボスの資源）で買うスキル**はどれも 1 Lv で、FF 1 個。

| ID | スキル |
|---|---|
| 2000 | ボムボール |
| 9001〜9006 | ささやき → にじむ境界 → 逆さの脈 → 緑のかけら → 名もない扉 → ワクチン研究所（不穏な一本道。`LevelDesign/ZombieVaccine.md`） |

参考：Node Buster では、ボスの資源（Purple）で買うスキルが 8 個、どれも 1 個で大きな効果（湧き +200%、攻撃範囲 +50〜100% など）。ツリーの序盤から後半まで散らしてあり、ボスを 1 体倒すたびに 1 つ取れる間隔になっている。

## 4. スキルツリーの UI

- ノードは `UI_SkillTree.prefab` の中の `pf_ui_skillTreeUnit` で、`skillIndex` がシートの ID。前提は、ノードごとに方向（上下左右と斜め）を最大 2 つ選ぶ（`prerequisiteDirectionA`・`B`。ルートの `isRoot` は選ばない）。その方向に隣り合うノードが前提になり、どちらかを取れば開く。間をあけてつなぐときは、`prerequisiteSteps`（前提までのマス数。ふつうは 1）を増やす。前提のスキル番号（`neighborSkillIndexes`）は `UI_SkillTreeManager` が方向から入れるので、手では書かない。方向を変えたら、`UI_SkillTreeManager` の右クリックメニュー「SkillTreeData_Update」でつながりの線を描き直す。
- シートやノードを直したら、`UI_SkillTreeManager` の右クリックメニュー `SkillTreeData_Update` を押す。データとつながりの線、デバッグ表示が新しくなる。
- **デバッグ表示**（`pf_ui_skillTreeUnit` の obj_Debug。エディタで止まっているときだけ出て、プレイ中は隠れる）：
  - ID と日本語の名前
  - Lv1 を取るのに要る資源のアイコンと量（`image_debugCost`・`tmp_debugCost`。値段がなければ「-」）

- **買ったときの動き**（2026-12-15）：買ったスキルはぽんと弾む（`UI_SkillTreeUnit.PlayPurchasePop`。強化しきったときは大きめに、少しひねる）。初めて取ったときは、取ったスキルどうしの線が灰色から黄色へ色づく（`UI_SkillTreeNodeCont.PlayFill`）。隠れていて今回出てきた隣のスキルは、0.15 秒後から 0.12 秒ずつずらして、小さい所からふわっと出し（`PlayReveal`）、つながりの線も真ん中から伸ばす。1 つ出るごとに `UI_SkillReveal` の音を鳴らす。セーブから読み込んだときは動かさない。時間は各スクリプトの先頭の定数で変えられる。
- **買えるスキルの光**（2026-12-16）：アウトゲームに入るたび（インゲームやタイトルから戻ったとき。タブを開き直したときは光らせない）、買えるスキル（`isEnhanceReady`）を 1 回だけ光らせる（`UI_SkillTreeManager.FlashAffordableAfterRefresh`、`UI_SkillTreeUnit.PlayAffordFlash`）。画面切り替えの幕が開ききって 0.15 秒たってから、左上から右下へ 0.04 秒ずつ（多いときも全体で 0.5 秒以内）ずらして光る。緑の輪（選択枠と同じ絵）が広がりながら消え、土台が一瞬白く光る。光はノードの見た目（`main`）の子として実行時に作り、ノード自身の大きさは変えない（詳細 UI の位置がずれないように）。音は鳴らさない。

## 5. 決まっていないこと・残っている作業

- **古い SkillTreeUnit シート**：もう読まない（SkillCost があるため）。消してよい。読み込みのコードの、古いシートへ戻る部分は、シートを消したあとに外してよい。
- **2010 レーザーボール**：前は AA 500 と BB 10 の 2 つを払っていた。今は AA 500 だけ。BB にするかは未定。
- ~~DD・EE で買うスキルがない~~：解決済み。2026-12-14 の SO では、DD のスキルが 7 個（合計 301）、EE のスキルが 9 個（合計 20,151）ある（`LevelDesign/README.md` 2 章の「資源の使い道」）。
- **FF の使い道が少ない**：FF で買えるのは 7 個で、ボムボールのほかはワクチンの一本道だけ。Node Buster のように、ツリーの各段の近くに「1 個で大きな効果」のスキルを置く案がある。
- **値段の釣り合い**：ステージの資源の倍率を AA だけにしていた間（2026-11-23〜25）は BB・CC が足りなかった。2026-11-25 に BB・CC にも倍率を掛けるように戻したので、値段はそのままでよいかを見直す（`LevelDesign/README.md` の記録を参照）。
