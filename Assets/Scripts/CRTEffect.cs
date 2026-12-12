using UnityEngine;

namespace MergeConflict
{
    [ExecuteInEditMode]
    [RequireComponent(typeof(Camera))]
    public class CRTEffect : MonoBehaviour
    {
        [SerializeField] private Material crtMaterial;

        [Range(0f, 0.08f)]
        [SerializeField] private float curvature = 0.015f;

        [Range(100f, 900f)]
        [SerializeField] private float scanlineCount = 360f;

        [Range(0f, 0.6f)]
        [SerializeField] private float scanlineIntensity = 0.18f;

        [Range(0f, 0.6f)]
        [SerializeField] private float vignetteIntensity = 0.22f;

        private static readonly int CurvatureId = Shader.PropertyToID("_Curvature");
        private static readonly int ScanlineCountId = Shader.PropertyToID("_ScanlineCount");
        private static readonly int ScanlineIntensityId = Shader.PropertyToID("_ScanlineIntensity");
        private static readonly int VignetteIntensityId = Shader.PropertyToID("_VignetteIntensity");

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (crtMaterial == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            crtMaterial.SetFloat(CurvatureId, curvature);
            crtMaterial.SetFloat(ScanlineCountId, scanlineCount);
            crtMaterial.SetFloat(ScanlineIntensityId, scanlineIntensity);
            crtMaterial.SetFloat(VignetteIntensityId, vignetteIntensity);

            Graphics.Blit(source, destination, crtMaterial);
        }
    }
}
