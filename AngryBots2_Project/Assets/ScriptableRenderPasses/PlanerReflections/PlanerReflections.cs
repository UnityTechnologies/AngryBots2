using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_RENDER_PIPELINE_UNIVERSAL
using UnityEngine.Rendering.Universal;
#endif

namespace UnityEngine.Experimental.Rendering.LightweightPipeline
{
#if UNITY_RENDER_PIPELINE_UNIVERSAL
    [ExecuteAlways]
    [ImageEffectAllowedInSceneView]
    public class PlanerReflections : MonoBehaviour
    {
        [System.Serializable]
        public enum ResolutionMulltiplier
        {
            Full,
            Half,
            Third,
            Quarter
        }

        [System.Serializable]
        public class PlanarReflectionSettings
        {
            public ResolutionMulltiplier m_ResolutionMultiplier = ResolutionMulltiplier.Full;
            public float m_ClipPlaneOffset = 0.07f;
            public LayerMask m_ReflectLayers = -1;
        }

        [SerializeField]
        public PlanarReflectionSettings m_settings = new PlanarReflectionSettings();

        public GameObject target;

        private Camera m_ReflectionCamera;
        private RenderTexture m_ReflectionTexture;
        private Vector2Int m_TextureSize = new Vector2Int(256, 128);
        private Vector2Int m_OldReflectionTextureSize;
        private bool m_IsRenderingReflection;

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += ExecuteBeforeCameraRender;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= ExecuteBeforeCameraRender;

            if (m_ReflectionCamera != null)
            {
                m_ReflectionCamera.targetTexture = null;
                DestroyImmediate(m_ReflectionCamera.gameObject);
                m_ReflectionCamera = null;
            }

            if (m_ReflectionTexture != null)
            {
                DestroyImmediate(m_ReflectionTexture);
                m_ReflectionTexture = null;
            }
        }

        private void ExecuteBeforeCameraRender(ScriptableRenderContext context, Camera camera)
        {
            if (!enabled || !gameObject.activeInHierarchy || camera == null || m_IsRenderingReflection)
            {
                return;
            }

            if (camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection)
            {
                return;
            }

            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset)
            {
                return;
            }

            UpdateReflectionCamera(camera);
            if (m_ReflectionCamera == null)
            {
                return;
            }

            bool previousFog = RenderSettings.fog;
            float previousLodBias = QualitySettings.lodBias;
            m_IsRenderingReflection = true;

            try
            {
                GL.invertCulling = true;
                RenderSettings.fog = false;
                QualitySettings.lodBias = previousLodBias * 0.25f;

                UniversalRenderPipeline.RenderSingleCamera(context, m_ReflectionCamera);
                Shader.SetGlobalTexture("_PlanarReflectionTexture", m_ReflectionTexture);
            }
            finally
            {
                GL.invertCulling = false;
                RenderSettings.fog = previousFog;
                QualitySettings.lodBias = previousLodBias;
                m_IsRenderingReflection = false;
            }
        }

        private void UpdateCamera(Camera source, Camera destination)
        {
            if (destination == null)
            {
                return;
            }

            destination.clearFlags = source.clearFlags;
            destination.backgroundColor = source.backgroundColor;
            destination.farClipPlane = source.farClipPlane;
            destination.nearClipPlane = source.nearClipPlane;
            destination.orthographic = source.orthographic;
            destination.fieldOfView = source.fieldOfView;
            destination.allowHDR = source.allowHDR;
            destination.useOcclusionCulling = false;
            destination.aspect = source.aspect;
            destination.orthographicSize = source.orthographicSize;
            destination.cullingMask = m_settings.m_ReflectLayers;
        }

        private void UpdateReflectionCamera(Camera realCamera)
        {
            if (m_ReflectionCamera == null)
            {
                m_ReflectionCamera = CreateMirrorObjects(realCamera);
            }

            EnsureReflectionTexture(realCamera);

            Vector3 pos = target != null ? target.transform.position : transform.position;
            Vector3 normal = target != null ? target.transform.up : transform.up;

            UpdateCamera(realCamera, m_ReflectionCamera);

            float d = -Vector3.Dot(normal, pos) - m_settings.m_ClipPlaneOffset;
            Vector4 reflectionPlane = new Vector4(normal.x, normal.y, normal.z, d);

            Matrix4x4 reflection = Matrix4x4.identity;
            reflection *= Matrix4x4.Scale(new Vector3(1f, -1f, 1f));
            CalculateReflectionMatrix(ref reflection, reflectionPlane);

            Vector3 oldPosition = realCamera.transform.position - new Vector3(0f, pos.y * 2f, 0f);
            Vector3 newPosition = ReflectPosition(oldPosition);

            m_ReflectionCamera.transform.forward = Vector3.Scale(realCamera.transform.forward, new Vector3(1f, -1f, 1f));
            m_ReflectionCamera.worldToCameraMatrix = realCamera.worldToCameraMatrix * reflection;

            Vector4 clipPlane = CameraSpacePlane(m_ReflectionCamera, pos - Vector3.up * 0.1f, normal, 1.0f);
            m_ReflectionCamera.projectionMatrix = realCamera.CalculateObliqueMatrix(clipPlane);
            m_ReflectionCamera.transform.position = newPosition;
        }

        private static void CalculateReflectionMatrix(ref Matrix4x4 reflectionMatrix, Vector4 plane)
        {
            reflectionMatrix.m00 = 1f - 2f * plane[0] * plane[0];
            reflectionMatrix.m01 = -2f * plane[0] * plane[1];
            reflectionMatrix.m02 = -2f * plane[0] * plane[2];
            reflectionMatrix.m03 = -2f * plane[3] * plane[0];

            reflectionMatrix.m10 = -2f * plane[1] * plane[0];
            reflectionMatrix.m11 = 1f - 2f * plane[1] * plane[1];
            reflectionMatrix.m12 = -2f * plane[1] * plane[2];
            reflectionMatrix.m13 = -2f * plane[3] * plane[1];

            reflectionMatrix.m20 = -2f * plane[2] * plane[0];
            reflectionMatrix.m21 = -2f * plane[2] * plane[1];
            reflectionMatrix.m22 = 1f - 2f * plane[2] * plane[2];
            reflectionMatrix.m23 = -2f * plane[3] * plane[2];

            reflectionMatrix.m30 = 0f;
            reflectionMatrix.m31 = 0f;
            reflectionMatrix.m32 = 0f;
            reflectionMatrix.m33 = 1f;
        }

        private static Vector3 ReflectPosition(Vector3 position)
        {
            return new Vector3(position.x, -position.y, position.z);
        }

        private float GetScaleValue()
        {
            return m_settings.m_ResolutionMultiplier switch
            {
                ResolutionMulltiplier.Full => 1f,
                ResolutionMulltiplier.Half => 0.5f,
                ResolutionMulltiplier.Third => 0.33f,
                ResolutionMulltiplier.Quarter => 0.25f,
                _ => 0.5f
            };
        }

        private Vector4 CameraSpacePlane(Camera camera, Vector3 position, Vector3 normal, float sideSign)
        {
            Vector3 offsetPosition = position + normal * m_settings.m_ClipPlaneOffset;
            Matrix4x4 worldToCamera = camera.worldToCameraMatrix;
            Vector3 cameraPosition = worldToCamera.MultiplyPoint(offsetPosition);
            Vector3 cameraNormal = worldToCamera.MultiplyVector(normal).normalized * sideSign;
            return new Vector4(cameraNormal.x, cameraNormal.y, cameraNormal.z, -Vector3.Dot(cameraPosition, cameraNormal));
        }

        private Camera CreateMirrorObjects(Camera currentCamera)
        {
            if (m_ReflectionCamera != null)
            {
                return m_ReflectionCamera;
            }

            GameObject reflectionObject = new GameObject(
                "Planar Refl Camera id" + GetInstanceID() + " for " + currentCamera.GetInstanceID(),
                typeof(Camera),
                typeof(Skybox),
                typeof(UniversalAdditionalCameraData));

            var cameraData = reflectionObject.GetComponent<UniversalAdditionalCameraData>();
            cameraData.renderShadows = false;
            cameraData.requiresColorOption = CameraOverrideOption.Off;
            cameraData.requiresDepthOption = CameraOverrideOption.Off;

            var reflectionCamera = reflectionObject.GetComponent<Camera>();
            reflectionCamera.transform.SetPositionAndRotation(transform.position, transform.rotation);
            reflectionCamera.targetTexture = m_ReflectionTexture;
            reflectionCamera.allowMSAA = false;
            reflectionCamera.depth = -10;
            reflectionCamera.enabled = false;
            reflectionObject.hideFlags = HideFlags.HideAndDontSave;

            EnsureReflectionTexture(currentCamera);
            return reflectionCamera;
        }

        private void EnsureReflectionTexture(Camera currentCamera)
        {
            float renderScale = 1f;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipelineAsset)
            {
                renderScale = pipelineAsset.renderScale;
            }

            float resolutionScale = renderScale * GetScaleValue();
            m_TextureSize.x = Mathf.ClosestPowerOfTwo(Mathf.Max(16, Mathf.RoundToInt(currentCamera.pixelWidth * resolutionScale)));
            m_TextureSize.y = Mathf.ClosestPowerOfTwo(Mathf.Max(16, Mathf.RoundToInt(currentCamera.pixelHeight * resolutionScale)));

            if (m_ReflectionTexture == null || m_TextureSize != m_OldReflectionTextureSize)
            {
                if (m_ReflectionTexture != null)
                {
                    DestroyImmediate(m_ReflectionTexture);
                }

                m_ReflectionTexture = new RenderTexture(
                    m_TextureSize.x,
                    m_TextureSize.y,
                    16,
                    currentCamera.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default);
                m_ReflectionTexture.useMipMap = false;
                m_ReflectionTexture.autoGenerateMips = false;
                m_ReflectionTexture.name = "_PlanarReflection" + GetInstanceID();
                m_ReflectionTexture.hideFlags = HideFlags.DontSave;
                m_OldReflectionTextureSize = m_TextureSize;
            }

            m_ReflectionTexture.DiscardContents();

            if (m_ReflectionCamera != null)
            {
                m_ReflectionCamera.targetTexture = m_ReflectionTexture;
            }

            Shader.SetGlobalTexture("_PlanarReflectionTexture", m_ReflectionTexture);
        }
    }
#else
    [ExecuteAlways]
    [ImageEffectAllowedInSceneView]
    public class PlanerReflections : MonoBehaviour
    {
        [System.Serializable]
        public enum ResolutionMulltiplier
        {
            Full,
            Half,
            Third,
            Quarter
        }

        [System.Serializable]
        public class PlanarReflectionSettings
        {
            public ResolutionMulltiplier m_ResolutionMultiplier = ResolutionMulltiplier.Full;
            public float m_ClipPlaneOffset = 0.07f;
            public LayerMask m_ReflectLayers = -1;
        }

        [SerializeField]
        public PlanarReflectionSettings m_settings = new PlanarReflectionSettings();

        public GameObject target;
    }
#endif
}
