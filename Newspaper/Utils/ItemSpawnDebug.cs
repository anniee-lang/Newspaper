using UnityEngine;
using UnityModManagerNet;
using DV.Items;

namespace Newspaper
{
    public static class ItemSpawnDebug
    {
        static GameObject _lastTest;

        public static void SpawnTestClipboard(UnityModManager.ModEntry mod)
        {
            var prefab = Resources.Load<GameObject>("Clipboard");
            if (prefab == null)
            {
                return;
            }

            Texture2D tex = RandomImageLoader.GetRandomTexture();
            if (tex == null)
            {
                return;
            }

            if (_lastTest != null)
                Object.Destroy(_lastTest);

            Camera cam = Camera.main;
            Vector3 pos = Vector3.zero;
            Quaternion rot = Quaternion.identity;

            if (cam != null)
            {
                pos = cam.transform.position + cam.transform.forward * 1.2f + Vector3.up * 0.2f;
                rot = Quaternion.LookRotation(cam.transform.forward, Vector3.up);
            }

            GameObject clip = Object.Instantiate(prefab, pos, rot);
            clip.name = "NewspaperClipboard_TEST";

            var grabAnchor = clip.GetComponent<FovBasedNonVRGrabAnchor>();
            if (grabAnchor != null)
            {
                grabAnchor.localPosition = new Vector3(0.05f, 0.1f, 0.03f);
                grabAnchor.localRotation = new Vector3(0f, 90f, -90f);

            }
            else
            {
                //dd
            }

            Transform parentForQuad = FindTablet(clip.transform);
            if (parentForQuad == null)
                parentForQuad = clip.transform;

            GameObject quad = CreateImageQuad(tex);
            quad.transform.SetParent(parentForQuad, false);
            quad.transform.localPosition = new Vector3(-0.01f, 0.01f, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, -90f, 0f);
            quad.transform.localScale = new Vector3(0.21f, 0.28f, 1f);

            _lastTest = clip;
        }

        static Transform FindTablet(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Tablet")
                    return t;
            }
            return null;
        }

        static GameObject CreateImageQuad(Texture2D tex)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "NewspaperImage";

            var col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);

            var renderer = go.GetComponent<MeshRenderer>();
            var mat = new Material(Shader.Find("Standard"));
            mat.mainTexture = tex;
            mat.SetTexture("_MainTex", tex);
            renderer.material = mat;

            return go;
        }
    }
}