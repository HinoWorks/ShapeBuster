# スクリプトのバグ調査（2026-12-21）

`Assets/Script` を読んで見つけた問題の一覧。コードはまだ直していない。直したら行の頭の `[ ]` を `[x]` にする。

- 重さ：**中** は遊んでいる人が気づく不具合、**低** はまれにしか起きないか、起きても困りにくいもの。
- 「確かめ方」は、エディタで起こすための手順。
- 行番号は 2026-12-21 時点（コミット 381374e）のもの。

## 一覧

| # | 重さ | 場所 | 内容 |
|---|---|---|---|
| 1 | 中（直した） | BlockSession.cs:660, 3758 | エンドレスで 10 分ほど生き残ると、ブロックの HP が int を超えて 1 になる |
| 2 | 中（直した） | BlockSession.cs:2049 / BlockWallBand.cs:89-94 | 照準の点線が、壁の加速帯・減速帯の手前で跳ね返る |
| 3 | 低（直した） | UI_Options.cs:120-126 / EndingFlow.cs:600 | 結末の確認を Esc で閉じると、同時にオプションが開く |
| 4 | 低（直した） | ResourceCont.cs:398-419 / EnemyGenerateManager.cs:44-53 | ランが終わった瞬間に吸い込み途中だった資源がもらえない |
| 5 | 低（直した） | BlockPiece.cs:1316, 1429, 1481, 2475 | 幕・失敗の止め中も、せっかち・再生・幽霊・回復ボスの時計が進む |
| 6 | 低（直した） | BlockSession.cs:1960 | 狙っている途中にウィンドウのフォーカスが外れると、狙ったままになる |
| 7 | 低（直した） | SaveLoader.cs:291-304 | バックグラウンドへ入るとき、プレイ時間だけ書き出さない |
| 8 | 低（直した） | GameWatcher.cs:104, 151 | `async void` の待ちが終了時にキャンセルされると、例外のログが出ることがある |
| 9 | 低（直さない） | SaveLoader.cs:507 | データを消したあと、読み込みの API も止まって null を返す |
| 10 | 低（直した） | SaveLoader.cs:705-718 | 案内の記録が壊れていたら、同じ案内が毎回出る |
| 11 | 低（直した） | StaticManager.cs:80-105 | 数字の短い表示（1.5K など）が、PC の地域設定で「1,5K」になる |
| 12 | 低（直した） | IngameRecordManager.cs:87-99 | ランの途中でゲームを落とすと、そのランの資源は入らない |
| 13 | 低（直した） | SkillTreeBonus.cs:445 | 1 回のダメージが約 21 億を超えると、ダメージが 1 になる |

---

## 1. エンドレスで HP があふれて 1 になる（中）

- [x] 直した（2026-12-21）

**場所**：`Block/BlockSession.cs:660`（`CurrentHp`）、`:3758`（`SplitDurability` の `total`）、`:3762-3770`（色数の上限を超えた分を足すところ）

**起きること**：エンドレス（段 12 をクリアしたあとの段 12）では、10 秒ごとに HP が 1.2 倍になる（`endlessHpRate`）。`CurrentHp` は `Mathf.RoundToInt(float)` で int にしているので、値が int の上限（約 21 億）を超えると `int.MinValue` になり、`Mathf.Max(1, …)` で **HP 1** のブロックが出る。

- 段 12 は `blockHpRate` 50000、`baseHp` 2、`hpStepRate` 1.5 なので、素の HP は 15 万。1.2 倍を 53 回（約 530 秒）掛けると上限を超える。ボスが出る時間（75 秒）からおよそ 10 分。
- 大きいブロックは `CurrentHp * scale` を先に掛けるので、もっと早くあふれる。
- 色数の上限（`SO_BlockLevel.MaxCount`）を超えた分を `current` に足すところでも、同じようにあふれる。

エンドレスの自己ベストは実績（`ACH_ENDLESS_TIME` は 120 秒）とリザルトに出るので、強いセーブで長く生き残ると、急に全部 1 発で壊れるようになる。

**確かめ方**：デバッグで `endlessHpRate` を 10 などにして段 12 のエンドレスを遊び、数十秒たったらブロックの HP を見る。

**直し方の案**：HP の計算を double（または long）でして、int の上限で止める。`(int)Math.Min(int.MaxValue, Math.Round(x))` のような関数を 1 つ作り、`CurrentHp`・`SplitDurability`・上限を超えた分の足し算で使う。HP そのものを long にするのは変更が大きいので、まず上限で止めるだけでよい。

**直したこと**：`BlockSession` に `ClampHp`（double で計算し、1〜`MaxBlockHp` に収める）を足し、`CurrentHp` と `SplitDurability` で使う。HP の上限 `MaxBlockHp` は 10 億（分裂やボスの回復で足しても int を超えないよう、int の上限の半分より下）。エンドレスで HP が 10 億に届いたら、そこから先は増えない。色の段に分ける処理は `SplitTotal` 1 つにまとめ、割り算と掛け算を long でするようにした。

## 2. 照準の点線が、壁の帯の手前で跳ね返る（中）

- [x] 直した（2026-12-21）

**場所**：`Block/BlockSession.cs:2049`（照準の予測の `Physics2D.CircleCast`）、`Block/BlockWallBand.cs:89-94`（帯のトリガー）

**起きること**：照準の予測は、レイヤー 0（壁）とブロックのレイヤーに `CircleCast` を飛ばし、当たった面で跳ね返す。壁の加速帯・減速帯（`pf_WallBand_Boost` / `pf_WallBand_Slow`）はレイヤー 0 に置かれ、壁の面からフィールド側へボールの直径の 0.6 倍ぶん張り出したトリガーを持つ。Physics2D の設定は「クエリがトリガーにも当たる」（`m_QueriesHitTriggers: 1`）なので、予測はこのトリガーの内側の面で跳ね返る。本物のボールはトリガーを通り抜けて壁で跳ね返るので、帯が出ている所だけ、点線と実際の軌道がずれる。

**確かめ方**：加速帯のスキルを取って遊び、帯が出たら、その帯へ向けて狙う。点線が壁より手前で折れる。

**直し方の案**：どれか 1 つ。
- 予測の `CircleCast` を `ContactFilter2D`（`useTriggers = false`）付きの形に変える。
- 帯のプレハブ（または `Init` の中）でレイヤーを専用のもの、または Ignore Raycast にする。

ほかに照準の予測に入るトリガーがあっても防げるので、1 つめの案が確実。

**直したこと**：照準の予測を `AimCast`（`ContactFilter2D` の `useTriggers = false` で、いちばん近い当たりを選ぶ）に変えた。帯のプレハブとレイヤーはそのまま。エディタで、トリガーの奥にある壁に当たるのを確かめた。

## 3. 結末の確認を Esc で閉じると、オプションも開く（低）

- [x] 直した（2026-12-21）

**場所**：`UI/Options/UI_Options.cs:120-126`（`CanOpen`）、`Ending/EndingFlow.cs:600`（`EndingDialog` の Esc）

**起きること**：「思い出す」の警告と「選んだ日に戻る」の確認（`EndingDialog`）は Esc で「やめる」になる。同じフレームに `UI_OptionsHotkey` も Esc を見てオプションを開く。`CanOpen` は `VaccineEnding.Playing` だけを見て、`EndingFlow.Playing` と `StoryIntro.Playing` を見ないため。

演出の文（オープニング・トゥルーエンド・タイトルの一言）を Esc で飛ばしたときも、黒い板の裏でオプションが開く。ただし多くは、そのあと画面が切り替わったときに閉じる（`SetGameState` で閉じる）。残るのは、確認の画面と「選んだ日に戻る」の白い光のあと。

**確かめ方**：わすれものを全部見つけてから「思い出す」を押し、警告が出たら Esc を押す。

**直し方の案**：`CanOpen` に `EndingFlow.Playing || StoryIntro.Playing` を足す。

**直したこと**：`UI_Options.CanOpen` で、`EndingFlow.Playing` と `StoryIntro.Playing` の間も開かないようにした。

## 4. ランが終わった瞬間に吸い込み途中だった資源がもらえない（低）

- [x] 直した（2026-12-21）

**場所**：`Resource/ResourceCont.cs:398-419`（`Release` で Tween を止める）、`Enemy/EnemyGenerateManager.cs:44-53`、`Common/StageTimeManager.cs:101`

**起きること**：資源は拾ってから、吸い込みの動き（0.2〜0.3 秒ほど）が終わったときに数える（`Collect` の `OnComplete`）。ボスを倒したときやデッドラインに着いたとき、`EnemyGenerateManager.Clear` が場の資源を全部プールへ戻し、そのとき `DOKill` で吸い込みの動きも止まるので、`OnComplete` が呼ばれず、その分はもらえない。最後に拾った数個が入らないことがある。

場にまだ落ちている資源が消えるのは、今の作り（ボールピット式）どおりと見ている。

**直し方の案**：`Clear` の前に、`isCollecting` の資源だけ先に数える（`Release` に「吸い込み途中なら値を渡してから戻す」処理を足す）。

**直したこと**：`ResourceCont.FinishCollectNow`（吸い込み途中なら、その場で数えて戻す）と `EnemyGenerateManager.FinishCollecting` を足した。ランが終わるとき（`InGame_End` の片付けの前、`StageTimeManager.FinishStage` の片付けの前、`IngameRecordManager.Save` の頭）に呼ぶ。購読の順番がどちらでも、記録を止める前に入る。その場で数えた分は、音と数字の表示は出さない。

## 5. 止め中も、一部のゾンビの時計が進む（低）

- [x] 直した（2026-12-21）

**場所**：`Block/BlockPiece.cs:1316`（`TickRegen`）、`:1429`（`TickGhost`）、`:1481`（`TickStep`）、`:2475`（`TickBossHeal`）

**起きること**：ほかの動き（落下・回転など）は `session.FieldMoving` が false の間（画面の幕、デッドラインに着いたあとの止め、片付け）は止まるが、この 4 つは止まらない。
- せっかちゾンビが、失敗の止めの間も 1 マスずつ下りる。
- 再生ゾンビ・回復するボスが、止めの間も回復する。
- 幽霊ゾンビが、止めの間も透けたり戻ったりする。

**直し方の案**：4 つの頭で `if (session != null && !session.FieldMoving) return;` を入れる（ほかの Tick と同じ形）。

**直したこと**：4 つの Tick の頭で `session.FieldMoving` を見て、止まっている間は時計を進めない（再生ゾンビの光る動きはそのまま）。

## 6. 狙っている途中にフォーカスが外れると、狙ったままになる（低）

- [x] 直した（2026-12-21）

**場所**：`Block/BlockSession.cs:1960`（`TickAim`）

**起きること**：F キーかマウスを押したまま Alt+Tab などでウィンドウを離れると、離したことを取りこぼして、狙っている状態（`aiming`・`aimingBall`）とカーソルの固定（`pinCursorUi`）が残る。もう一度押して離せば戻る。

**直し方の案**：`OnApplicationFocus(false)` で狙いを取りやめる（`CancelLaunch` と同じ処理）。または毎フレーム、押しているかどうか（`isPressed`）も見て、押していなければ取りやめる。

**直したこと**：押していないのに「離した」が来なかったら、`CancelAim` で撃たずに狙いをやめる（小さく引いて離したときと同じ片付け）。フォーカスに限らず、離したことを取りこぼしたときは全部これで戻る。

## 7. バックグラウンドへ入るとき、プレイ時間だけ書き出さない（低）

- [x] 直した（2026-12-21）

**場所**：`Common/SaveLoader.cs:291-304`（`OnApplicationPause`）

**起きること**：`OnDestroy`・`OnApplicationQuit`・`SaveNow` は `PlayTimeRecord.Flush()` を呼ぶが、`OnApplicationPause` だけ呼ばない。PC では `OnApplicationQuit` が呼ばれるのでほとんど困らないが、強制終了の前にバックグラウンドへ入っていた分は残らない。

**直し方の案**：`OnApplicationPause` に `PlayTimeRecord.Flush();` を足す。

**直したこと**：`OnApplicationPause` に `PlayTimeRecord.Flush()` を足した。

## 8. `async void` のキャンセルで、例外のログが出ることがある（低）

- [x] 直した（2026-12-21）

**場所**：`Common/GameWatcher.cs:104`（`SetGameStateWhenReady`）、`:151`（`EnterIngame`）

**起きること**：どちらも `async void` で、`GetCancellationTokenOnDestroy` で待っている。待っている間にゲームを終了する（または再生を止める）と `OperationCanceledException` が投げられ、受け止める所がないので、未処理の例外としてログに出ることがある。遊ぶ上での害はない。

**直し方の案**：`async UniTaskVoid` にして `.Forget()` で呼ぶか、`SuppressCancellationThrow()` で待つ。

**直したこと**：`SetGameStateWhenReady` と `EnterIngame` を `async UniTaskVoid` にして `.Forget()` で呼ぶ。UniTaskVoid はキャンセルの例外をログに出さない。

## 9. データを消したあと、読み込みも止まる（低）

- [x] 直さない（2026-12-21）

**場所**：`Common/SaveLoader.cs:507`（`EnqueueMethod`）

**起きること**：データを消したあと（`SaveBlocked`）は、書き込みを止めるために `EnqueueMethod` が何もしない。読み込みの API（`Get_SkillTreeData` など）も同じキューを通るので、null を返す。消したらすぐ終了する作りなので今は困らないが、終了までの間に画面を作り直すと、スキルが全部 0 に見える。

**直し方の案**：止めるのは書き込みだけにする（読み込みは `SaveBlocked` でも走らせる）。

**直さない理由**：データを消すとセーブのファイルそのものが無くなるので、読み込みを走らせても「何も無い」が返る。null を返す今の動きが正しい結果と同じで、困ることはない。

## 10. 案内の記録が壊れていたら、同じ案内が毎回出る（低）

- [x] 直した（2026-12-21）

**場所**：`Common/SaveLoader.cs:705-718`（`SaveTutorialShown`）

**起きること**：案内の記録が読めなかったとき（`tutorialLoadFailed`）は、ディスクに書かないだけでなく、手元の一覧（`tutorialShownIndices`）にも足さない。そのため、その起動の間も、同じ案内が条件を満たすたびに出る。

**直し方の案**：ディスクへの書き込みだけ止め、手元の一覧には足す。

**直したこと**：壊れた記録の上には書かないまま、手元の一覧には足すようにした。

## 11. 数字の短い表示が、地域設定で「1,5K」になる（低）

- [x] 直した（2026-12-21）

**場所**：`Common/StaticManager.cs:80-105`（`Get_BigintegerToString`）、`:123-153`

**起きること**：`ToString("f1")` は PC の地域設定の小数点を使うので、ドイツ語・フランス語などの地域では「1,5K」と出る。ゲームの言語（日本語・英語）とずれる。`:123-153` は同じ地域設定で `float.Parse` するので、こわれはしない。

**直し方の案**：`ToString("f1", CultureInfo.InvariantCulture)` にする（`ConvertMine` は既にそうしている）。

**直したこと**：`ToString("f1")` と `float.Parse` に `CultureInfo.InvariantCulture` を付けた。ドイツ語の地域設定でも「1.5K」と出るのを確かめた。

## 12. ランの途中でゲームを落とすと、そのランの資源は入らない（低・仕様の確認）

- [x] 直した（2026-12-21）

**場所**：`Common/IngameRecordManager.cs:87-99`

**起きること**：ランで拾った資源は、ランが終わったとき（`InGame_End`）かクリアしたときに、まとめてセーブへ入る。インゲームにはタイトルへ戻る道はないので、起きるのはゲームを閉じたとき（Alt+F4 など）だけ。そのランの資源は入らない。ただし、にくしみ（段 14）は拾うたびに手元に足していて、終了時に書くので残る。資源とにくしみで扱いが違う。

**直し方の案**：仕様なら、このままでよい。残したいなら、`OnApplicationQuit` で記録中のランを確定する。

**直したこと**：ランの途中でゲームを閉じたら（`IngameRecordManager.OnApplicationQuit`）、負けて終わったときと同じように、そこまでの資源を確定する。エディタで再生を止めたときも確定するので、プレイテストではセーブの退避を忘れないこと。

## 13. 1 回のダメージが約 21 億を超えると 1 になる（低）

- [x] 直した（2026-12-21）

**場所**：`Common/SkillTreeBonus.cs:445`（`RoundDamage`）、`Block/BlockPiece.cs` のダメージを掛ける所（751・761・796 など）

**起きること**：`(int)Math.Round(value)` は int を超えると `int.MinValue` になり、`Math.Max(0, …)` で 0、呼んだ側の `Max(1, …)` で 1 になる。今の数値では届かないはずだが、エンドレスで HP を double にしたり（1 の直し方）、攻撃力を大きく伸ばすスキルを足したりすると起きうる。

**直し方の案**：1 と同じく、int の上限で止める関数を通す。

**直したこと**：`RoundDamage` を 10 億（`SkillTreeBonus.MaxDamage`＝ブロックの HP の上限）で止める。もぐもぐボスの口の弱点（2.5 倍）も `RoundDamage` を通すようにした。

---

## 調べて問題なしとしたもの

- `BlockSession` のブロック一覧を逆順に回して `Hit` する所：同じフレームで消えるのは当たったブロックだけで、分裂・ガラスは末尾に足すので、抜けや二重はない。
- `TurretFollowUp`・`PoisonZone`・`BallFlash` はクラスなので、ループの中で書き換えても元に反映される。
- `SaveConvert`（変換の途中経過と資源の増減をまとめて書く所）：ほかのキーを消さずに足している。
- ボスを倒したときの `Time.timeScale = 0`：先に `StaticManager.ResetGameTime()` を呼び、終わると 1 に戻す。片付け（`Clear`）でも戻す。
- 段 14（stageIndex 13）は Stage シートに無いので、エンドレスの判定（最後の段＝12）には入らない。
- 画面の幕がかかっている間は `LateUpdate` が先に戻るので、F やクリックで狙いは始まらない。
- オプションはタイトルとアウトゲームでしか開かないので、インゲームで止めたまま撃てることはない。
- 復讐のツリーのノードは普通のスキルツリーとは別に並べるので、わすれものの「スキルを全部取った」の判定に入らない。
- Steam の実績・マイルストーン・図鑑・ワクチン・わすれもの・変換：保存の取りこぼしや二重の加算は見つからなかった。

## 参考（バグではないが、重さが気になる所）

- マイルストーンの `ProgressChanged` はダメージのたびに出る。表示中の `UI_MileStoneUnit` は、そのたびに `TryGetState`（項目の状態を作り直す）を呼ぶ。インゲーム中にマイルストーンの画面が有効なままだと、1 ヒットごとに全項目ぶん動く。
- `BestiaryRuntime.Changed` は倒すたびに出て、`UI_OutGameManager.RefreshBestiaryNew` とマイルストーンの研究 Lv の合計を、そのたびに数え直す。

## 読んだ範囲

- 全部読んだ：`Common`（`DataBase.cs` を除く）、`Block`、`Resource`、`Enemy`、`Milestone`、`Bestiary`、`Vaccine`、`Forgotten`、`Ending`（`EndingHud` は保存と状態の所だけ）、`Steam`、`UI/Options`、`UI/Out/ConvertMine`・`UI_ConvertPanel`・`StoryIntro`・`UI_BackToTitleButton`、`UI/In/UI_ResultManager`。
- 要所だけ読んだ：`BlockPiece`（約 2,500 行のうち、当たり・壊れ方・再生・幽霊・せっかち・回転・食べる／吐く・盾・召喚・ボスの回復）、`UI_SkillTreeManager`（強化の流れ）、`UI_SkillTreeUnit`（読み込み）、`UI_OutGameManager`（購読）。
- 読んでいない：`DataBase.cs`（エディタのシート読み込み）、`Debug/`、`Effect/`、`SO/` の定義、`UI/Base`・`UI/Title`・`UI/In` の残り（HUD・ダメージ数値・照準の情報など）、`UI/Out` の図鑑・ワクチン・わすれもの・ステージ選択の画面。見た目の部品が多く、データを壊すような処理は少ないので後回しにした。
