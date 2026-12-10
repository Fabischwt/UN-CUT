using UnityEngine;

namespace Uncut
{
    public sealed class UncutEnvironment : MonoBehaviour
    {
        [SerializeField] Transform monitor;
        [SerializeField] Transform laptop;
        [SerializeField] Transform investigationBoard;
        [SerializeField] Transform timeline;
        [SerializeField] Transform typewriter;
        [SerializeField] Transform phone;
        [SerializeField] Renderer monitorScreen;

        MaterialPropertyBlock materialProperties;

        public bool TryGetStationScreenRect(string station, Camera sceneCamera, out Rect rect)
        {
            rect = default;
            if (sceneCamera == null)
                return false;

            Transform target = GetStationTarget(station);
            if (target == null)
                return false;

            var renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return false;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;
            bool visibleCorner = false;

            for (int corner = 0; corner < 8; corner++)
            {
                var worldPoint = new Vector3(
                    (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                var viewportPoint = sceneCamera.WorldToViewportPoint(worldPoint);
                if (viewportPoint.z <= sceneCamera.nearClipPlane)
                    continue;

                visibleCorner = true;
                minX = Mathf.Min(minX, viewportPoint.x * 1440f);
                minY = Mathf.Min(minY, viewportPoint.y * 810f);
                maxX = Mathf.Max(maxX, viewportPoint.x * 1440f);
                maxY = Mathf.Max(maxY, viewportPoint.y * 810f);
            }

            if (!visibleCorner)
                return false;

            float x = minX;
            float y = 810f - maxY;
            float width = maxX - minX;
            float height = maxY - minY;
            rect = new Rect(x - 10f, y - 10f, width + 20f, height + 20f);
            return rect.width > 0f && rect.height > 0f;
        }

        public void SetMonitorPoster(Texture texture)
        {
            if (monitorScreen == null)
                return;

            if (materialProperties == null)
                materialProperties = new MaterialPropertyBlock();
            monitorScreen.GetPropertyBlock(materialProperties);
            materialProperties.SetTexture("_BaseMap", texture);
            materialProperties.SetTexture("_MainTex", texture);
            materialProperties.SetTexture("_EmissionMap", texture);
            monitorScreen.SetPropertyBlock(materialProperties);
        }

        public Transform GetStationTarget(string station)
        {
            switch (station)
            {
                case "video": return monitor;
                case "research": return laptop;
                case "board": return investigationBoard;
                case "timeline": return timeline;
                case "publish": return typewriter;
                case "phone": return phone;
                default: return null;
            }
        }
    }
}

