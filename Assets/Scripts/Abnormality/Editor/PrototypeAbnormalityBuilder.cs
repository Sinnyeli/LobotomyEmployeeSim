using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Creates (or updates) the prototype's abnormalities: one AbnormalityData asset and one
// placeholder prefab each (a coloured sphere with its name floating above it), with its
// behaviour scripts attached. Swap in real models later by replacing abnormalityPrefab.
// Run Tools > Abnormalities > Build Prototype Abnormalities after changing anything here.
// Values written here overwrite the assets, so tune numbers in this file, not in the inspector.
public static class PrototypeAbnormalityBuilder
{
    private const string DataFolder = "Assets/Prefabs/ScriptableObject/Abnormality";
    private const string PrefabFolder = "Assets/Prefabs/Abnormality";
    private const string AbnormalityLayer = "Abnormality";
    private const float SphereSize = 1.2f;
    private const float SphereHeight = 1.2f;


    private class Definition
    {
        public string fileName;
        public string displayName;
        public string code;
        public string description;
        public int actionsRequired;
        public int maxCounter;
        public int counterDropOnBad;
        public int counterDropOnNeutral;
        public int counterDropOnGood;
        public int counterDropOnAbandon;
        public Dictionary<WorkType, float[]> successByLevel = new Dictionary<WorkType, float[]>();
        public Type[] behaviours = new Type[0];
        public Color color = Color.white;
    }


    // --------------------------------------------------
    // THE PROTOTYPE SET
    // --------------------------------------------------

    private static IEnumerable<Definition> Definitions()
    {
        // 01: calming abnormality. Good work soothes the worker; filling the quota here
        // soothes the whole wing. Name and look are placeholders until the final design.
        yield return new Definition
        {
            fileName = "P01_ListeningLantern",
            displayName = "The Listening Lantern",
            code = "P-01",
            description =
                "A hanging lantern whose flame leans toward whoever speaks to it. " +
                "Employees confide in it quietly, and leave calmer than they came in.",
            actionsRequired = 6,
            maxCounter = 0, // no counter
            successByLevel =
            {
                { WorkType.Instinct,   new[] { 0.5f, 0.4f, 0.3f, 0.3f, 0.3f } },
                { WorkType.Insight,    new[] { 0.7f, 0.7f, 0.5f, 0.5f, 0.5f } },
                { WorkType.Attachment, new[] { 0.7f, 0.7f, 0.7f, 0.7f, 0.7f } },
                { WorkType.Repression, new[] { 0.5f, 0.4f, 0.3f, 0.3f, 0.3f } }
            },
            behaviours = new[] { typeof(SanityHealBehaviour) },
            color = new Color(1f, 0.75f, 0.3f)
        };
    }


    // --------------------------------------------------
    // BUILD
    // --------------------------------------------------

    [MenuItem("Tools/Abnormalities/Build Prototype Abnormalities")]
    public static void BuildAll()
    {
        EnsureFolder(DataFolder);
        EnsureFolder(PrefabFolder);

        int count = 0;

        foreach (Definition definition in Definitions())
        {
            Build(definition);
            count++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Built " + count + " prototype abnormalities.");
    }


    private static void Build(Definition d)
    {
        // Data asset
        string dataPath = DataFolder + "/" + d.fileName + ".asset";
        AbnormalityData data = AssetDatabase.LoadAssetAtPath<AbnormalityData>(dataPath);

        if (data == null)
        {
            data = ScriptableObject.CreateInstance<AbnormalityData>();
            AssetDatabase.CreateAsset(data, dataPath);
        }

        data.abnormalityName = d.displayName;
        data.abnormalityCode = d.code;
        data.description = d.description;
        data.actionsRequired = d.actionsRequired;
        data.maxCounter = d.maxCounter;
        data.counterDropOnBad = d.counterDropOnBad;
        data.counterDropOnNeutral = d.counterDropOnNeutral;
        data.counterDropOnGood = d.counterDropOnGood;
        data.counterDropOnAbandon = d.counterDropOnAbandon;

        List<AbnormalityWorkResponse> responses = new List<AbnormalityWorkResponse>();

        foreach (KeyValuePair<WorkType, float[]> pair in d.successByLevel)
        {
            responses.Add(new AbnormalityWorkResponse
            {
                workType = pair.Key,
                successByLevel = pair.Value
            });
        }

        data.workResponses = responses.ToArray();

        // Prefab
        string prefabPath = PrefabFolder + "/" + d.fileName + ".prefab";
        GameObject root = new GameObject(d.fileName);

        try
        {
            SphereCollider body = root.AddComponent<SphereCollider>();
            body.center = new Vector3(0f, SphereHeight, 0f);
            body.radius = SphereSize * 0.5f;

            Abnormality abnormality = root.AddComponent<Abnormality>();
            root.AddComponent<AbnormalityController>();

            foreach (Type behaviour in d.behaviours)
            {
                root.AddComponent(behaviour);
            }

            SerializedObject so = new SerializedObject(abnormality);
            so.FindProperty("abnormalityData").objectReferenceValue = data;
            so.ApplyModifiedPropertiesWithoutUndo();

            Part(root, PrimitiveType.Sphere, "Body", new Vector3(0f, SphereHeight, 0f), Vector3.one * SphereSize, d.color);
            AddLabel(root, d.displayName);

            SetLayer(root, LayerMask.NameToLayer(AbnormalityLayer));

            data.abnormalityPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }

        EditorUtility.SetDirty(data);
    }


    // --------------------------------------------------
    // HELPERS
    // --------------------------------------------------

    // A coloured primitive for the greybox look. Its own collider is removed; the root's box is used.
    private static GameObject Part(GameObject root, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(root.transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;

        UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());

        Renderer renderer = part.GetComponent<Renderer>();
        Material material = new Material(renderer.sharedMaterial) { color = color };
        string materialPath = PrefabFolder + "/Materials/" + root.name + "_" + name + ".mat";

        EnsureFolder(PrefabFolder + "/Materials");
        AssetDatabase.DeleteAsset(materialPath);
        AssetDatabase.CreateAsset(material, materialPath);
        renderer.sharedMaterial = material;

        return part;
    }


    // Floating name over the sphere. FloatingLabel turns it to the camera and refreshes the text from the data.
    private static void AddLabel(GameObject root, string text)
    {
        GameObject label = new GameObject("Name Label");
        label.transform.SetParent(root.transform, false);
        label.transform.localPosition = new Vector3(0f, SphereHeight + SphereSize * 0.5f + 0.5f, 0f);

        TextMesh mesh = label.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.fontSize = 64;
        mesh.characterSize = 0.05f;
        mesh.color = Color.white;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (font != null)
        {
            mesh.font = font;
            label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        label.AddComponent<FloatingLabel>();
    }


    private static void SetLayer(GameObject root, int layer)
    {
        if (layer < 0)
        {
            Debug.LogWarning("No '" + AbnormalityLayer + "' layer found; prefabs keep the Default layer.");

            return;
        }

        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = layer;
        }
    }


    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
