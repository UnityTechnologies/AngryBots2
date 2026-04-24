using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class DebugCanvasManager : MonoBehaviour
{
    [Header("General References")]
    public Canvas debugWindow;
    public GameObject fpsDisplay;
    public GameObject postProcessingVolumes;

    [System.Serializable]
    public struct LWRPAssetSettings
    {
        public string qualityName;
        public RenderPipelineAsset qualityRenderPipelineAsset;
        public GameObject qualitySelectedDisplay;
    }

    [Header("LWRP Asset Switch Settings")]
    public LWRPAssetSettings[] lwrpAssetSettings;
    private int currentLWRPAssetID = 2;
    public Text currentLWRPAssetInfo;

    void Start()
    {
        HideUI();
    }

    void HideUI()
    {
        debugWindow.enabled = false;
        fpsDisplay.SetActive(false);
    }

    public void ToggleDebugWindow(bool newState)
    {
        debugWindow.enabled = newState;
    }

    public void ToggleFPSDisplay(bool newState)
    {
        fpsDisplay.SetActive(newState);
    }

    public void TogglePostProcessing(bool newState)
    {
        postProcessingVolumes.SetActive(newState);
    }

    public void SwitchLWRPAsset(int newAssetID)
    {
        GraphicsSettings.renderPipelineAsset = lwrpAssetSettings[newAssetID].qualityRenderPipelineAsset;
        UpdateLWRPAssetUI(newAssetID);
    }

    void UpdateLWRPAssetUI(int newAssetID)
    {
        lwrpAssetSettings[currentLWRPAssetID].qualitySelectedDisplay.SetActive(false);
        currentLWRPAssetID = newAssetID;
        lwrpAssetSettings[currentLWRPAssetID].qualitySelectedDisplay.SetActive(true);

        RenderPipelineAsset asset = GraphicsSettings.renderPipelineAsset;
        string assetInfoString = asset != null ? "Render Pipeline: " + asset.name : "Render Pipeline: Built-in";
        currentLWRPAssetInfo.text = assetInfoString;
    }
}
