using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Ferramenta de editor: cria as conquistas da fusão duplicando uma conquista que já existe.
// Menu: Slime Farm > Criar conquistas de fusão. Conquistas que já existem são puladas.
public static class FusionAchievementsBuilder
{
    private struct AchievementData
    {
        public string objectName, title, description, type;
        public long target, reward;

        public AchievementData(string objectName, string title, string description, string type, long target, long reward)
        {
            this.objectName = objectName;
            this.title = title;
            this.description = description;
            this.type = type;
            this.target = target;
            this.reward = reward;
        }
    }

    private static readonly AchievementData[] achievements =
    {
        new AchievementData("FirstFusion", "Alquimista Iniciante", "Faça sua primeira fusão.", "Fusoes", 1, 300),
        new AchievementData("FiveSuccessfulFusions", "Deu Certo!", "Faça 5 fusões com sucesso.", "FusoesComSucesso", 5, 1500),
        new AchievementData("TenFusions", "Persistente", "Faça 10 fusões, dando certo ou não.", "Fusoes", 10, 2000),
        new AchievementData("MasterAlchemist", "Mestre Alquimista", "Faça 25 fusões com sucesso.", "FusoesComSucesso", 25, 10000),
    };

    [MenuItem("Slime Farm/Criar conquistas de fusão")]
    public static void Build()
    {
        GameObject achievementsCanvas = FindInScene("Canvas Achievements");
        GameObject alchemy = FindInScene("Alchemy");
        if (achievementsCanvas == null)
        {
            Debug.LogError("[Conquistas] Não achei 'Canvas Achievements' na cena aberta.");
            return;
        }

        Transform content = achievementsCanvas.transform.Find("AchievementsPanel/Achievements List/Viewport/Content");
        if (content == null)
        {
            Debug.LogError("[Conquistas] Não achei a lista de conquistas (AchievementsPanel/Achievements List/Viewport/Content).");
            return;
        }

        // Modelo: a última conquista que já usa o AchievementButton
        GameObject template = null;
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            if (content.GetChild(i).GetComponentInChildren<AchievementButton>(true) != null)
            {
                template = content.GetChild(i).gameObject;
                break;
            }
        }
        if (template == null)
        {
            Debug.LogError("[Conquistas] Nenhuma conquista com AchievementButton para usar de modelo.");
            return;
        }

        Sprite icon = alchemy != null ? alchemy.GetComponent<Image>().sprite : null;
        int created = 0;

        foreach (AchievementData data in achievements)
        {
            if (content.Find(data.objectName) != null)
                continue;

            GameObject item = Object.Instantiate(template, content);
            Undo.RegisterCreatedObjectUndo(item, "Criar conquistas de fusão");
            item.name = data.objectName;
            item.tag = "Untagged";

            item.transform.Find("NameText").GetComponent<TMP_Text>().text = data.title;
            item.transform.Find("DescriptionText").GetComponent<TMP_Text>().text = data.description;
            if (icon != null)
                item.transform.Find("Icon").GetComponent<Image>().sprite = icon;

            AchievementButton button = item.GetComponentInChildren<AchievementButton>(true);
            SerializedObject so = new SerializedObject(button);
            SerializedProperty typeProp = so.FindProperty("type");
            typeProp.enumValueIndex = System.Array.IndexOf(typeProp.enumNames, data.type);
            so.FindProperty("target").longValue = data.target;
            so.FindProperty("reward").longValue = data.reward;
            so.ApplyModifiedProperties();

            created++;
        }

        EditorSceneManager.MarkSceneDirty(content.gameObject.scene);
        Debug.Log("[Conquistas] " + created + " conquistas de fusão criadas. Salve a cena (Ctrl+S).");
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
