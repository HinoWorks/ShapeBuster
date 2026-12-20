using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using UnityEngine.Networking;
using System;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class DataBase : MonoBehaviour
{
    /*
        public static DataBase Inst;
        void Awake()
        {
            if (Inst == null) { Inst = this; }
            else { Destroy(this); }
        }
        */

    // --- GSS Load Setting --
    //https://docs.google.com/spreadsheets/d/18r14I3b0cia4TxMk525C686vuO6sjbfO5Cd16gWzNes/edit?usp=sharing
    //https://docs.google.com/spreadsheets/d/196MZMdtOL4CrDTLsYSusSHm0Ku0qwbFzoPRsczOKKE0/edit?usp=sharing
    private string SheetID = "196MZMdtOL4CrDTLsYSusSHm0Ku0qwbFzoPRsczOKKE0";

    string tqx = "tqx=out:csv";




    [Header("GSS Load data")]
    [SerializeField] SO_StageData mSO_StageData;
    [SerializeField] SO_SoundData mSO_SoundData;
    [SerializeField] SO_SkillTreeData mSO_SkillTreeData;
    [SerializeField] SO_MilestoneData mSO_MilestoneData;
    [SerializeField] SO_Locale mSO_Locale;
    [SerializeField] SO_BallData mSO_BallData;
    [SerializeField] SO_BestiaryData mSO_BestiaryData;
    public async UniTask LoadData()
    {
        //await DataLoad_CursorUnitData();
        await DataLoad_StageData();
        await DataLoad_SkillTreeData();
        await DataLoad_MilestoneData();
        await DataLoad_Locale();
        await DataLoad_BallData();
        await DataLoad_BestiaryData();
        await DataLoad_ConvertData();
        await DataLoad_ForgottenData();
        await DataLoad_RevengeData();

#if UNITY_EDITOR
        Debug.Log($"<color=yellow>End Master Data update!</color>");
        await UniTask.Delay(200, true);

        //EditorUtility.SetDirty(mSO_CursorUnitData);
        EditorUtility.SetDirty(mSO_StageData);
        EditorUtility.SetDirty(mSO_SkillTreeData);
        if (mSO_MilestoneData != null)
            EditorUtility.SetDirty(mSO_MilestoneData);
        if (mSO_Locale != null)
            EditorUtility.SetDirty(mSO_Locale);
        if (mSO_BallData != null)
            EditorUtility.SetDirty(mSO_BallData);
        if (mSO_BestiaryData != null)
            EditorUtility.SetDirty(mSO_BestiaryData);
        if (SOLoader.ConvertData != null)
            EditorUtility.SetDirty(SOLoader.ConvertData);
        if (SOLoader.ForgottenData != null)
            EditorUtility.SetDirty(SOLoader.ForgottenData);
        if (SOLoader.RevengeData != null)
            EditorUtility.SetDirty(SOLoader.RevengeData);
        Loc.Reload();

        // -- save --
        AssetDatabase.SaveAssets();
#endif
    }


    // スキルツリーのみ更新
    public async UniTask SkillTreeData_Update()
    {
        //await DataLoad_SkillTreeData();
#if UNITY_EDITOR
        //EditorUtility.SetDirty(mSO_SkillTreeData);
#endif
    }

    private async UniTask DataLoad_StageData()
    {
        var loadData = await DataLoad("Stage");
        var convData = CSVSerializer.Deserialize<StageData>(loadData);
        mSO_StageData.stageDatas = convData;
        mSO_StageData.ApplyBlockCampaign();

    }
    private async UniTask DataLoad_SkillTreeData()
    {
        var loadData = await DataLoad("SkillBase");
        var convData = CSVSerializer.Deserialize<SkillTreeBase>(loadData);
        mSO_SkillTreeData.KeepIcons(convData);
        mSO_SkillTreeData.skillTreeBases = convData;

        // 値段は SkillCost シート（1 スキル 1 行、資源 1 つ、Lv1… を右へ）から読む。
        // シートが無いと gviz は先頭のシートを返すので、見出しで見分け、無ければ古い SkillTreeUnit を読む。
        var units = SO_SkillTreeData.UnitsFromCostSheet(CSVSerializer.ParseCSV(await DataLoad("SkillCost")));
        if (units == null)
        {
            Debug.LogWarning("SkillCost シートが見つからないので、SkillTreeUnit シートから値段を読みます。");
            units = CSVSerializer.Deserialize<SkillTreeUnit>(await DataLoad("SkillTreeUnit"));
        }
        mSO_SkillTreeData.skillTreeUnits = units;
        mSO_SkillTreeData.ApplyImportedText();
        mSO_SkillTreeData.ApplyLimitsFromUnits();
        mSO_SkillTreeData.DropOrphanUnits();
    }


    private async UniTask DataLoad_MilestoneData()
    {
        if (mSO_MilestoneData == null) return;

        try
        {
            var loadData = await DataLoad("Milestone");
            mSO_MilestoneData.milestoneDatas = CSVSerializer.Deserialize<MilestoneData>(loadData);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"MilestoneData の読み込みをスキップしました。{e.Message}");
        }
    }

    private async UniTask DataLoad_BallData()
    {
        if (mSO_BallData == null) return;

        try
        {
            var loadData = await DataLoad("Ball");
            mSO_BallData.ApplyImported(CSVSerializer.Deserialize<BallData>(loadData));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Ball の読み込みをスキップしました。{e.Message}");
        }
    }

    private async UniTask DataLoad_BestiaryData()
    {
        if (mSO_BestiaryData == null) return;

        try
        {
            var loadData = await DataLoad("Bestiary");
            mSO_BestiaryData.ApplyImported(CSVSerializer.Deserialize<BestiaryData>(loadData));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Bestiary の読み込みをスキップしました。{e.Message}");
        }
    }

    // 変換速度の段。シーンの参照は増やさず、SOLoader から取る。
    private async UniTask DataLoad_ConvertData()
    {
        var data = SOLoader.ConvertData;
        if (data == null)
        {
            Debug.LogWarning("SO_ConvertData が無いので、Convert の読み込みをスキップしました。");
            return;
        }

        try
        {
            var rows = CSVSerializer.ParseCSV(await DataLoad("Convert"));
            if (!data.TryImport(rows, out string error))
                Debug.LogWarning($"Convert は読み込まず、今の中身を残しました。{error}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Convert の読み込みをスキップしました。{e.Message}");
        }
    }

    // わすれもの（真相を匂わせる物）の調べる値段。Convert と同じく、間違いがあれば今の中身を残す。
    private async UniTask DataLoad_ForgottenData()
    {
        var data = SOLoader.ForgottenData;
        if (data == null)
        {
            Debug.LogWarning("SO_ForgottenData が無いので、Forgotten の読み込みをスキップしました。");
            return;
        }

        try
        {
            var rows = CSVSerializer.ParseCSV(await DataLoad("Forgotten"));
            if (!data.TryImport(rows, out string error))
            {
                Debug.LogWarning($"Forgotten は読み込まず、今の中身を残しました。{error}");
                return;
            }
            foreach (var warning in data.Warnings())
                Debug.LogWarning($"Forgotten：{warning}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Forgotten の読み込みをスキップしました。{e.Message}");
        }
    }

    // 復讐のツリー（裏スキルツリー）の効果・値段・位置・前提。Forgotten と同じく、間違いがあれば今の中身を残す。
    private async UniTask DataLoad_RevengeData()
    {
        var data = SOLoader.RevengeData;
        if (data == null)
        {
            Debug.LogWarning("SO_RevengeData が無いので、Revenge の読み込みをスキップしました。");
            return;
        }

        try
        {
            var rows = CSVSerializer.ParseCSV(await DataLoad("Revenge"));
            if (!data.TryImport(rows, out string error))
            {
                Debug.LogWarning($"Revenge は読み込まず、今の中身を残しました。{error}");
                return;
            }
            foreach (var warning in data.Warnings())
                Debug.LogWarning($"Revenge：{warning}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Revenge の読み込みをスキップしました。{e.Message}");
        }
    }

    private async UniTask DataLoad_Locale()
    {
        if (mSO_Locale == null) return;

        try
        {
            var loadData = await DataLoad("Locale");
            var loaded = CSVSerializer.Deserialize<LocaleEntry>(loadData);
            if (loaded == null || loaded.Length == 0)
            {
                Debug.LogWarning("Locale シートが空だったので、読み込みをスキップしました。");
                return;
            }

            // Locale はシートが正本。シートに無い行は SO_Locale から消えるので、消える行があれば確かめる
            var removed = mSO_Locale.KeysMissingIn(loaded);
            if (removed.Count > 0)
            {
#if UNITY_EDITOR
                var shown = new List<string>();
                for (int i = 0; i < removed.Count && i < 20; i++) shown.Add(removed[i]);
                string message = $"シートに無い {removed.Count} 件を SO_Locale から消して、シートの内容で置き換えます。\n\n"
                    + string.Join("\n", shown) + (removed.Count > shown.Count ? "\n…" : "");
                if (!EditorUtility.DisplayDialog("Locale の読み込み", message, "消して置き換える", "Locale は読み込まない"))
                {
                    Debug.Log("Locale の読み込みを取りやめました。SO_Locale は変えていません。");
                    return;
                }
#endif
                Debug.Log($"Locale：シートに無い {removed.Count} 件を消しました。{string.Join(", ", removed)}");
            }
            mSO_Locale.Replace(loaded);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Locale の読み込みをスキップしました。{e.Message}");
        }
    }




    private async UniTask<string> DataLoad(string _sheetName)
    {
        string url = "https://docs.google.com/spreadsheets/d/" + SheetID + "/gviz/tq?" + tqx + "&sheet=" + _sheetName;
        UnityWebRequest request = UnityWebRequest.Get(url);
        await request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.ConnectionError
                || request.result == UnityWebRequest.Result.DataProcessingError
                    || request.result == UnityWebRequest.Result.ProtocolError)
        {
            Debug.Log(request.error);
        }
        else { Debug.Log(request.downloadHandler.text); }
        return request.downloadHandler.text;
    }





    /*
    private async UniTask DataLoad_EnahnceData_Ball_()
    {
        string SheetName = "EnhanceData_Ball";

        string url = "https://docs.google.com/spreadsheets/d/" + SheetID + "/gviz/tq?" + tqx + "&sheet=" + SheetName;
        UnityWebRequest request = UnityWebRequest.Get(url);
        await request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.ConnectionError
                || request.result == UnityWebRequest.Result.DataProcessingError
                    || request.result == UnityWebRequest.Result.ProtocolError)
        {
            Debug.Log(request.error);
        }
        else { Debug.Log(request.downloadHandler.text); }

        // -- create MasterData --
        //var convData = CSVSerializer.Deserialize<HintData>(request.downloadHandler.text);
        //mSO_HintData.hintDatas = convData;
    }*/






    #region -- loader 参考 --
    /*
    [MenuItem("Tools/マスターデータビルド/ローカル環境のマスターデータを最新にする")]
    public static async void LocalBuildMasterData()
    {
        Debug.Log("Build Master Data Start");

        var (names, jsons) = await GetSpreadSheetJsons();
        var datas = await GenerateMasterDatas(names, jsons);

        if (datas == null)
        {
            EditorUtility.DisplayDialog("マスターデータビルド", $"マスターデータのビルドに失敗しました。", "OK");
            return;
        }

        await SaveMasterDatas(names, datas);

        EditorUtility.DisplayDialog("マスターデータビルド", $"マスターデータのビルド・保存が完了しました。", "OK");
    }
    private static async UniTask<string[]> GetSpreadSheetNames()
    {
        var baseUrl = $"https://sheets.googleapis.com/v4/spreadsheets/{SpreadSheetId}?key={SpreadSheetAPIKey}";
        var baseJson = await WebRequestUtil.DownloadJsonAsync(baseUrl);
        var root = JsonConvert.DeserializeObject<SpreadSheet_Root>(baseJson);
        var list = new List<string>();
        foreach (var sheet in root.Sheets)
        {
            if (!sheet.Properties.Title.Contains("ignore_")) list.Add(sheet.Properties.Title);
        }
        return list.ToArray();
    }

    private static async UniTask<(string[] names, string[] jsons)> GetSpreadSheetJsons()
    {
        var sheetNames = await GetSpreadSheetNames();

        string[] jsons = new string[sheetNames.Length];

        await UniTask.Run(() =>
        {
            Parallel.For(0, jsons.Length, i =>
            {
                var name = sheetNames[i];
                var url = $"https://sheets.googleapis.com/v4/spreadsheets/{SpreadSheetId}/values/{name}?key={SpreadSheetAPIKey}";
                jsons[i] = WebRequestUtil.DownloadJson(url);
            });
        });

        return (sheetNames, jsons);
    }

    private static async UniTask SaveMasterDatas(string[] names, MasterData[][] datas)
    {
        var init = ClientAPI.Inst;
        var hasLocalServerPath = EditorPrefs.HasKey("LocalServerPath");
        await UniTask.Run(async () =>
        {
            await UniTask.SwitchToMainThread();

            var versions = new MasterDataVersions();
            versions.Version = "0.0";
            versions.Data = new MasterDataVersion[names.Length];
            var dstPath = Path.Combine(EditorPrefs.GetString("LocalServerPath"), "master_data", "0.0");
            if (hasLocalServerPath)
            {
                if (Directory.Exists(dstPath)) Directory.Delete(dstPath, true);
                Directory.CreateDirectory(dstPath);
            }
            var assetPath = Application.dataPath;
            Parallel.For(0, datas.Length, i =>
            {
                UniTask.SwitchToMainThread();
                try
                {
                    var data = datas[i];
                    var name = names[i];
                    var root = new MasterDataRoot<MasterData>()
                    {
                        Name = name,
                        Version = "0.0",
                        Data = data,
                    };
                    var json = JsonConvert.SerializeObject(root, Formatting.Indented);
                    Debug.Log(name + " = " + json);
                    EncryptUtil.SaveObject(ClientAPI.GetMasterDataPath(name), root);
                    if (ClientAPI.NetworkEnv == "None")
                    {
                        EncryptUtil.SaveObject(Path.Combine(assetPath, "ClientApi/Resources/NoNetworkMasterData", name + ".bytes"), root);
                    }

                    if (!hasLocalServerPath)
                    {
                        Debug.LogWarning("ローカルサーバー用のマスターデータの出力先が指定されていません。[Edit]-[Preferences...]-[Local Server]-[Local server path]を指定してください。");
                    }
                    else
                    {
                        versions.Data[i] = new MasterDataVersion()
                        {
                            Name = names[i],
                        };

                        File.WriteAllText(Path.Combine(dstPath, names[i].ToLower() + ".json"), JsonConvert.SerializeObject(root));
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError(ex);
                }
            });
            if (hasLocalServerPath)
            {
                File.WriteAllText(Path.Combine(EditorPrefs.GetString("LocalServerPath"), "master_data", "latest_version.json"), JsonConvert.SerializeObject(versions));
            }

            EncryptUtil.SaveObject(ClientAPI.MasterVerPath, versions);
        });

        if (ClientAPI.NetworkEnv == "None")
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }*/
    #endregion

}