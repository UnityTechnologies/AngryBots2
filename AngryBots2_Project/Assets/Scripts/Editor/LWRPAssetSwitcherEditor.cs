using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

public class LWRPAssetSwitcherEditor : EditorWindow
{
    [MenuItem("Tools/LWRP Asset Switcher")]
    public static void ShowExample()
    {
        var window = GetWindow<LWRPAssetSwitcherEditor>();
        window.minSize = new Vector2(320, 320);
        window.titleContent = new GUIContent("LWRP Asset Switcher");
    }

    public void OnEnable()
    {
        var root = rootVisualElement;
        root.Clear();

        var assetInputs = new VisualElement();
        assetInputs.style.flexDirection = FlexDirection.Row;

        assetInputs.Add(new Label("High Quality:"));

        var objectField = new ObjectField
        {
            objectType = typeof(RenderPipelineAsset)
        };
        objectField.style.width = 300;
        assetInputs.Add(objectField);

        assetInputs.Add(new Toggle());
        root.Add(assetInputs);
    }
}
