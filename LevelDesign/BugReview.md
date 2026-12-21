# スクリプトのバグ調査（2026-12-21）

`Assets/Script` を読んで見つけた問題の一覧。コードはまだ直していない。直したら行の頭の `[ ]` を `[x]` にする。

- 重さ：**中** は遊んでいる人が気づく不具合、**低** はまれにしか起きないか、起きても困りにくいもの。
- 「確かめ方」は、エディタで起こすための手順。
- 行番号は 2026-12-21 時点（コミット 381374e）のもの。14 からあとは、UI の残りを読んで足したもので、行番号はコミット 1e31483 のもの。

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
| 14 | 低（直した） | UI_ResourceCounter.cs:188-218 | 資源の欄の数字が、指数の表示に従わない。単位の境目で一瞬大きな数が出る |
| 15 | 低（直した） | UI_SkillTreeDetail.cs:282-357 ほか | 地域設定で数字の書き方が変わる所が、ほかにも残っている（11 の続き） |
| 16 | 低（直した） | UI_SkillTreeManager.cs:408-414 | オプションなどを開いている間も、後ろのスキルツリーがドラッグ・ホイール・R で動く |
| 17 | 低（直した） | UI_EndingTitle.cs:221-225 | 「選んだ日に戻る」の文字が、言語を切り替えると四角になる |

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

## 14. 資源の欄の数字が、指数の表示に従わない。単位の境目で一瞬大きな数が出る（低）

- [x] 直した（2026-12-21）

**場所**：`UI/In/UI_ResourceCounter.cs:188-218`（`Set_ResourceMod`）。アウトゲームの上の資源の欄と、インゲームの左上の資源の欄の両方がここを通る。

**起きること**：
- 数を `StaticManager.Get_BigintegerToUnit`（K・M などの単位）だけで出すので、オプションで数字の表示を「指数」にしても、資源の欄だけは「1.2 M」のまま。値段やリザルトは指数で出るので、画面の中でそろわない。
- 増えたときの数え上げは、前の数（単位なしの float）から新しい数へ 0.2 秒かけて動かし、新しい単位を付けて出す。999.9 K から 1.0 M に上がると、「999.9 M」から「1.0 M」へ数え下がって見える（一瞬、桁違いの数が出る）。
- 増えるたびに数え上げを新しく足し、前のものを止めない。続けて拾うと、いくつもの数え上げが同じ数を取り合う（最後に始めたものが最後に終わるので、止まったときの数は合う）。
- `ToString("F1")` は地域設定の小数点を使う（15 と同じ）。

**確かめ方**：オプションで数字の表示を「指数」にしてアウトゲームの資源の欄を見る。または、資源を 999,900 くらいにしてから拾い、1,000,000 を超える瞬間の欄を見る。

**直し方の案**：数え上げを BigInteger で行い（リザルトの `PlayCountUp` と同じく、割合を BigInteger で掛ける）、出すのは `Get_BigintegerToString` に任せる。新しく数え上げる前に、前の動きを `Kill` する。

**直したこと**：`UI_ResourceCounter` の数え上げを BigInteger で行い、書き方は `Get_BigintegerToString` に任せる（指数の表示にも従う）。続けて増えたら前の数え上げを止め、今出している数から数え直す。オプションで数字の表示を変えたら、次に増えるのを待たずに出し直す。

## 15. 地域設定で数字の書き方が変わる所が、ほかにも残っている（低・11 の続き）

- [x] 直した（2026-12-21）

**場所**：
- `UI/Out/SkillTree/UI_SkillTreeDetail.cs:282, 295, 340-357`（スキルの説明の「+12.5 %」など。`ToString("F1")`・`"F0"`）
- `UI/Out/Bestiary/UI_BestiaryManager.cs:377, 402, 422, 429`（倒した数・ゲージの数・効果の % ・ボスのタイム）
- `UI/Out/Vaccine/UI_VaccineManager.cs:113, 126`（注いだ量・注ぐ値段）
- `Ending/EndingHud.cs:115, 491`（にくしみの数・復讐のツリーの値段）
- `UI/Out/UI_ConvertPanel.cs:169`（変換速度を上げる値段）
- `UI/In/UI_ResourceCounter.cs:207, 211`（14 の場所）

**起きること**：11 で直した `StaticManager` のほかにも、PC の地域設定に従って数を書く所がある。ドイツ語の地域設定では、スキルの説明が「+12,5 %」、図鑑の倒した数が「1.234」（千の区切りが点）になる。ゲームの言語（日本語・英語）の書き方とずれる。

**確かめ方**：エディタで `CultureInfo.CurrentCulture` を de-DE にしてから、スキルの説明や図鑑を開く（11 を確かめたときと同じやり方）。

**直し方の案**：1 か所ずつ `CultureInfo.InvariantCulture` を付けるより、起動したときに `CultureInfo.DefaultThreadCurrentCulture` と `CultureInfo.CurrentCulture` を `InvariantCulture` にするほうが漏れがない（`RuntimeInitializeOnLoadMethod(BeforeSceneLoad)` で 1 回）。このゲームは数を英語の書き方（1,234.5）で出せばよいので、これで全部そろう。

**直したこと**：起動したとき（`StaticManager.UseInvariantCulture`、`BeforeSceneLoad`）に、数の書き方を英語の形にそろえた。エディタでドイツ語の地域設定にして、「12,5」「1.234」が「12.5」「1,234」になるのを確かめた。

## 16. オプションなどを開いている間も、後ろのスキルツリーがドラッグ・ホイール・R で動く（低）

- [x] 直した（2026-12-21）

**場所**：`UI/Out/SkillTree/UI_SkillTreeManager.cs:408-414`（`IsTreeInteractive`）、`:476-499`（`HandlePan`）

**起きること**：スキルツリーのドラッグ・ホイールでの拡大・R での位置のリセットは、マウスとキーを直接読んでいる。止めるのは、復讐のツリーが開いているとき（`EndingHud.TreeOpen`）と、アウトゲームのキャンバスが消えているときだけ。オプション・ステージ選択・結末の確認（`EndingDialog`）を開いている間も、後ろのツリーが動く。たとえば、オプションで音量のつまみを左右にドラッグすると、後ろのツリーも一緒に横へ動く。押した所がスキルのマスなら動かさない（`PointerHitsSkillUnit`）が、それ以外の UI の上では止めない。

**確かめ方**：スキルツリーのタブで、Esc でオプションを開き、音量のつまみをドラッグする。閉じるとツリーの位置がずれている。オプションを開いたままホイールを回しても、後ろのツリーの大きさが変わる。

**直し方の案**：押したとき・ホイールのときに、マウスの下の一番手前の UI（`RaycastAll` の先頭）がツリーの表示（`scrollContent` の親）の中かを見て、中でなければ動かさない。こうすると、あとから足すポップアップにも効く。手早く直すなら、`IsTreeInteractive` に `UI_Options.Inst.IsOpen`・`EndingFlow.Playing`・`StoryIntro.Playing`・`VaccineEnding.Playing`・ステージ選択が開いているか、を足す。

**直したこと**：押したとき・ホイール・R のときに、マウスの下の一番手前の UI がスキルツリーの画面（`UI_SkillTree`）の中かを見て、中でなければ動かさない（`PointerOnTree`）。ツリーの何もない所は全面の `backBase` に当たるので、ふだんのドラッグはそのまま。オプション（`Canvas_Option`）とステージ選択はツリーの外にあるので止まる。

## 17. 「選んだ日に戻る」の文字が、言語を切り替えると四角になる（低）

- [x] 直した（2026-12-21）

**場所**：`Ending/UI_EndingTitle.cs:221-225`（`SetRestoreLabel`）

**起きること**：タイトルの「選んだ日に戻る」のボタンは、「終了」ボタンを複製して作る。言語が変わったときは文だけを入れ直し、フォントを替えない（ほかの所のように `Loc.UseFont` を呼ばない）。英語で起動してから、タイトルのオプションで日本語に切り替えると、英語用のフォント（ThaleahFat）に日本語の文が入り、「□□□□□□□」になる。日本語から英語に切り替えたときは、英語の文が日本語用のフォントのまま出て、隣の「終了」と書体がそろわない。コードを読んで見つけたもので、エディタではまだ起こしていない。

**確かめ方**：どちらかの結末を見たセーブで、言語を英語にして起動する。タイトルでオプションを開き、日本語に切り替えて、「選んだ日に戻る」を見る。

**直し方の案**：`SetRestoreLabel` で、文を入れる前に `Loc.UseFont(restoreLabel)` を呼ぶ。

**直したこと**：`SetRestoreLabel` で、文を入れる前に `Loc.UseFont` を呼ぶ。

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
- `HButton`：押せない状態や、親の `CanvasGroup` で止まっているときの音とカーソルの表示。画面が閉じたときに、つぶれたまま・傾いたままにならない。
- スキルのマス（`UI_SkillTreeUnit`）：ボタンは子の `main` にあるので、ボタンの大きさの動きと、マス自身の弾み（カーソルが外れたのを弾み終わりまで待つ所）はぶつからない。
- スキルを強化する流れ：払ったあとに保存の読み直しが合わなければ、払った分を戻す。押している間は `currentState` で二重に押せない。
- ダメージの数字のプール、ボールの列（`UI_BallQueue`）、照準の情報（`UI_BlockCursorInfo`）：片付けと、隠したときのマウスの矢印の戻し。照準の情報はランの片付けで消えるので、矢印が隠れたままにはならない。
- 図鑑・ワクチン・わすれものの画面のボタン：結果で音を変え、押せないときは文字の色とエラー音で知らせる。資源が変換で増えるのは 0.5 秒ごとに見直す。

## 参考（バグではないが、重さが気になる所）

- マイルストーンの `ProgressChanged` はダメージのたびに出る。表示中の `UI_MileStoneUnit` は、そのたびに `TryGetState`（項目の状態を作り直す）を呼ぶ。インゲーム中にマイルストーンの画面が有効なままだと、1 ヒットごとに全項目ぶん動く。
- `BestiaryRuntime.Changed` は倒すたびに出て、`UI_OutGameManager.RefreshBestiaryNew` とマイルストーンの研究 Lv の合計を、そのたびに数え直す。
- 「アジトへ」ボタン（`Canvas_OutGame/button_revengeStart`）の文字は、プレハブでは英語用のフォントのまま「アジトへ」が入っている。エディタでシーンを開くと「文字がフォントに無い」という警告が出る。遊ぶときは `UI_LocalizedText` がフォントを替えるので、四角にはならない。

## 読んだ範囲

- 全部読んだ：`Common`（`DataBase.cs` を除く）、`Block`、`Resource`、`Enemy`、`Milestone`、`Bestiary`、`Vaccine`、`Forgotten`、`Ending`（`EndingHud` は保存と状態の所だけ）、`Steam`、`UI/Options`、`UI/Out/ConvertMine`・`UI_ConvertPanel`・`StoryIntro`・`UI_BackToTitleButton`、`UI/In/UI_ResultManager`。
- 要所だけ読んだ：`BlockPiece`（約 2,500 行のうち、当たり・壊れ方・再生・幽霊・せっかち・回転・食べる／吐く・盾・召喚・ボスの回復）、`UI_SkillTreeManager`（強化の流れ）、`UI_SkillTreeUnit`（読み込み）、`UI_OutGameManager`（購読）。
- 追加で読んだ（2026-12-21）：`UI/Base`、`UI/Title`、`UI/In` の残り（HUD・ダメージの数字・照準の情報・ボールの列・エンドレスのタイマー・操作ガイド）、`UI/Out` のスキルツリー（`UI_SkillTreeManager`・`UI_SkillTreeUnit`・`UI_SkillTreeDetail`）・ステージ選択・Start と「アジトへ」のボタン・図鑑・ワクチン・わすれもの・資源の説明、`Ending` の UI（`EndingHud`・`UI_EndingTitle`・復讐のツリーの部品）。
- 要所だけ読んだ：`UI_OutGameManager`、`UI_MileStoneManager`・`UI_MileStoneUnit`、`UI_BestiaryCard`、`UI_VaccineFlask`、`UI_CuredEffect`、`UI_SkillTreeNodeCont`、`UI/Options` の部品（購読の外し忘れと、動きの止め忘れを探した）。
- 読んでいない：`DataBase.cs`（エディタのシート読み込み）、`Debug/`、`Effect/`、`SO/` の定義。
