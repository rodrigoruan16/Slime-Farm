using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Ferramenta de editor: monta o painel de Síntese copiando o visual da Enciclopédia.
// Menu: Slime Farm > Criar painel de Síntese. Só precisa rodar uma vez.
public static class SynthesisPanelBuilder
{
    [MenuItem("Slime Farm/Criar painel de Síntese")]
    public static void Build()
    {
        if (FindInScene("Canvas Synthesis") != null)
        {
            EditorUtility.DisplayDialog("Síntese", "O painel de Síntese já existe na cena (Canvas Synthesis).", "OK");
            return;
        }

        GameObject encyclopediaCanvas = FindInScene("Canvas Encyclopedia");
        GameObject manager = FindInScene("Manager");
        GameObject alchemy = FindInScene("Alchemy");
        if (encyclopediaCanvas == null || manager == null || alchemy == null)
        {
            Debug.LogError("[Síntese] Não achei 'Canvas Encyclopedia', 'Manager' ou o botão 'Alchemy' na cena aberta.");
            return;
        }

        // Nomes bonitos e silhueta, tirados da Enciclopédia
        Dictionary<string, string> names = new Dictionary<string, string>();
        Sprite lockedSprite = null;
        foreach (EncyclopediaEntry entry in encyclopediaCanvas.GetComponentsInChildren<EncyclopediaEntry>(true))
        {
            SerializedObject so = new SerializedObject(entry);
            GameObject prefab = so.FindProperty("slimePrefab").objectReferenceValue as GameObject;
            if (prefab != null)
                names[prefab.name] = so.FindProperty("displayName").stringValue;
            if (lockedSprite == null)
                lockedSprite = so.FindProperty("lockedSprite").objectReferenceValue as Sprite;
        }

        // Ordem dos níveis: mesma regra usada pelo GameManager no jogo
        GameManager gm = manager.GetComponent<GameManager>();
        SerializedProperty listProp = new SerializedObject(gm).FindProperty("slimePrefabsList");
        GameObject[] list = new GameObject[listProp.arraySize];
        for (int i = 0; i < list.Length; i++)
            list[i] = listProp.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
        List<GameObject> tiers = GameManager.BuildFusionTiers(list, 3);

        // 1) Copia o canvas da Enciclopédia
        GameObject canvas = Object.Instantiate(encyclopediaCanvas, encyclopediaCanvas.transform.parent);
        canvas.name = "Canvas Synthesis";
        Undo.RegisterCreatedObjectUndo(canvas, "Criar painel de Síntese");

        Object.DestroyImmediate(canvas.transform.Find("EncyclopediaButton").gameObject);

        Transform panel = canvas.transform.Find("EncyclopediaPanel");
        panel.name = "SynthesisPanel";
        Transform listTransform = panel.Find("Encyclopedia List");
        listTransform.name = "Synthesis List";
        panel.Find("Title").GetComponent<TMP_Text>().text = "Síntese";

        Transform content = listTransform.Find("Viewport/Content");

        // Os itens são cópias do prefab EncyclopediaItem: desconecta do prefab
        for (int i = 0; i < content.childCount; i++)
        {
            GameObject child = content.GetChild(i).gameObject;
            if (PrefabUtility.IsOutermostPrefabInstanceRoot(child))
                PrefabUtility.UnpackPrefabInstance(child, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        // 2) Usa o primeiro item como modelo de linha e apaga os outros
        for (int i = content.childCount - 1; i >= 1; i--)
            Object.DestroyImmediate(content.GetChild(i).gameObject);

        GameObject template = content.GetChild(0).gameObject;
        EncyclopediaEntry oldEntry = template.GetComponent<EncyclopediaEntry>();
        if (oldEntry != null)
            Object.DestroyImmediate(oldEntry);
        template.AddComponent<SynthesisRow>();

        // 3) Uma linha por nível de slime
        for (int i = 0; i < tiers.Count; i++)
        {
            GameObject row = i == 0 ? template : Object.Instantiate(template, content);
            row.name = "Fuse " + tiers[i].name;

            string displayName = names.TryGetValue(tiers[i].name, out string n) ? n : tiers[i].name;
            SynthesisRow synthesisRow = row.GetComponent<SynthesisRow>();
            synthesisRow.Setup(tiers[i], displayName, lockedSprite);
            EditorUtility.SetDirty(synthesisRow);
        }

        // 4) Liga o botão Alchemy e o botão de fechar ao painel
        PanelScript panelScript = manager.GetComponent<PanelScript>();
        SetOpenPanelListener(alchemy.GetComponent<Button>(), panelScript, panel.gameObject);
        SetOpenPanelListener(panel.Find("CloseButton").GetComponent<Button>(), panelScript, panel.gameObject);

        // 5) Registra o painel no PanelScript (para fechar os outros ao abrir)
        SerializedObject pso = new SerializedObject(panelScript);
        SerializedProperty panels = pso.FindProperty("panels");
        panels.arraySize++;
        panels.GetArrayElementAtIndex(panels.arraySize - 1).objectReferenceValue = panel.gameObject;
        pso.ApplyModifiedProperties();

        panel.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(canvas.scene);
        Selection.activeGameObject = panel.gameObject;
        Debug.Log("[Síntese] Painel criado com " + tiers.Count + " linhas. Salve a cena (Ctrl+S).");
    }

    private static void SetOpenPanelListener(Button button, PanelScript panelScript, GameObject panel)
    {
        Undo.RecordObject(button, "Ligar botão da Síntese");
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddObjectPersistentListener<GameObject>(button.onClick, panelScript.OpenPanel, panel);
        EditorUtility.SetDirty(button);
    }

    private static GameObject FindInScene(string name)
    {
        foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (t.name == name && t.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(t))
                return t.gameObject;
        }
        return null;
    }
}
