using System.Collections;
using System.Collections.Generic;
using DV.Booklets;
using DV.Items;
using HarmonyLib;
using UnityEngine;

namespace Newspaper
{
    [HarmonyPatch(typeof(BookletCreator), nameof(BookletCreator.CreateJobOverview))]
    public static class BookletCreator_CreateJobOverview_Patch
    {
        static GameObject _blank;

        const float Num2 = 0.90f;
        const float Num3 = 0.90f;
        const float DropHeight = 0.08f;
        const float ClientRangeSqrDistance = 250000f;

        public static void ClearBlank(GameObject go)
        {
            if (_blank == go)
                _blank = null;
        }

        internal static void TryClientProximitySpawn(Vector3 playerPosition, Quaternion playerRotation)
        {
            if (!TryGetNearestSurface(playerPosition, out _, out Transform surfaceT, out string stationName))
                return;

            if ((surfaceT.position - playerPosition).sqrMagnitude > ClientRangeSqrDistance)
                return;

            SpawnBlank(playerPosition, playerRotation, null);
        }

        static void Postfix(
            JobOverview __result,
            Vector3 position,
            Quaternion rotation,
            Transform parent)
        {
            if (_blank != null)
            {
                float dist = Vector3.Distance(_blank.transform.position, position);
                if (dist < 3f)
                    return;

                Object.Destroy(_blank);
                _blank = null;
            }

            if (__result == null)
            {
                SpawnBlank(position, rotation, parent);
                return;
            }

            __result.StartCoroutine(SpawnAfterSettle(__result, position, rotation, parent));
        }

        static IEnumerator SpawnAfterSettle(
            JobOverview overview,
            Vector3 position,
            Quaternion rotation,
            Transform parent)
        {
            yield return new WaitForSeconds(0.5f);

            if (_blank != null)
                yield break;

            Vector3 basePos = position;
            Quaternion baseRot = rotation;

            if (overview != null)
            {
                basePos = overview.transform.position;
                baseRot = overview.transform.rotation;
            }

            SpawnBlank(basePos, baseRot, parent);
        }
        
        static void SpawnBlank(Vector3 position, Quaternion rotation, Transform parent)
        {
            if (Main.Settings != null && Main.Settings.ShowDemoLocations)
                DemoLocator.GenerateDemonstratorJson();

            Vector3 dropPos;
            Quaternion dropRot;
            string stationName;
            PlaceOnSurface(position, rotation, out dropPos, out dropRot, out stationName);

            if (_blank != null)
            {
                float dist = Vector3.Distance(_blank.transform.position, dropPos);
                if (dist < 3f)
                    return;
                Object.Destroy(_blank);
                _blank = null;
            }

            Texture2D tex = GetTextureForSpawn(stationName);
            if (tex == null)
                return;

            _blank = CreateBlankClipboard(tex, dropPos, dropRot, parent);
        }

        static Texture2D GetTextureForSpawn(string stationName)
        {
            Texture2D special = SpecialImageManager.TryGetSpecialTexture();
            if (special != null)
                return special;

            if (MPUtil.IsMultiplayerActive && !string.IsNullOrEmpty(stationName))
            {
                int? number = MPUtil.GetNewsNumberForStation(stationName);
                if (!number.HasValue)
                    return null;                                    

                Texture2D assigned = RandomImageLoader.GetTextureByNumber(number.Value);
                if (assigned == null)
                    return null;

                MPUtil.ReportStationRead(stationName);
                return assigned;
            }

            return RandomImageLoader.GetRandomTexture();
        }

        static void PlaceOnSurface(Vector3 position, Quaternion rotation, out Vector3 outPosition, out Quaternion outRotation, out string stationName)
        {
            if (TryGetNearestSurface(position, out object surface, out Transform surfaceT, out stationName))
            {
                float xSize = GetSurfaceSize(surface, "xSize");
                float zSize = GetSurfaceSize(surface, "zSize");

                Vector3 local = new Vector3(
                    xSize * (0.5f - Num2) * 0.95f,
                    DropHeight,
                    zSize * (0.5f - Num3) * 1f);

                outPosition = surfaceT.TransformPoint(local);
                outRotation = surfaceT.rotation * Quaternion.Euler(0, 180, 0);
                return;
            }

            Vector3 side = rotation * new Vector3(0.15f - 0.21f * 0.5f, 0f, 0f);
            outPosition = position + side + Vector3.up * DropHeight;
            outRotation = rotation * Quaternion.Euler(0, 180, 0);
        }

        static float GetSurfaceSize(object surface, string name)
        {
            var t = Traverse.Create(surface);
            float v = t.Field(name).GetValue<float>();
            if (v == 0f)
                v = t.Property(name).GetValue<float>();
            return v;
        }

        static bool TryGetNearestSurface(Vector3 position, out object surface, out Transform surfaceT, out string stationName)
        {
            surface = null;
            surfaceT = null;
            stationName = null;

            object closestSurface = null;
            Transform closestT = null;
            string closestName = null;
            float closestDist = float.MaxValue;

            var stations = GetAllStations();
            if (stations == null)
                return false;

            foreach (StationController station in stations)
            {
                if (station == null)
                    continue;

                var s = Traverse.Create(station).Field("jobBookletSpawnSurface").GetValue();
                if (s == null)
                    continue;

                Transform st = Traverse.Create(s).Property("transform").GetValue<Transform>();
                if (st == null && s is Component c)
                    st = c.transform;
                if (st == null)
                    continue;

                float dist = Vector3.Distance(st.position, position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closestSurface = s;
                    closestT = st;
                    closestName = station.name;
                }
            }

            if (closestT == null)
                return false;

            surface = closestSurface;
            surfaceT = closestT;
            stationName = closestName;
            return true;
        }

        static IEnumerable<StationController> GetAllStations()
        {
            try
            {
                var field = AccessTools.Field(typeof(StationController), "allStations");
                if (field != null)
                {
                    var list = field.GetValue(null);
                    if (list is IEnumerable<StationController> typed)
                        return typed;
                }
            }
            catch { }

            return Object.FindObjectsOfType<StationController>();
        }

        static GameObject CreateBlankClipboard(
            Texture2D tex,
            Vector3 position,
            Quaternion rotation,
            Transform parent)
        {
            var prefab = Resources.Load<GameObject>("Clipboard");
            if (prefab == null)
                return null;

            GameObject clip = Object.Instantiate(prefab, position, rotation);
            clip.name = "NewspaperClipboard";

            if (parent != null)
                clip.transform.SetParent(parent, true);

            var grabAnchor = clip.GetComponent<FovBasedNonVRGrabAnchor>();
            if (grabAnchor != null)
            {
                grabAnchor.localPosition = new Vector3(0.05f, 0.1f, 0.03f);
                grabAnchor.localRotation = new Vector3(0f, 90f, -90f);
            }

            Transform tablet = FindTablet(clip.transform);
            if (tablet == null)
                tablet = clip.transform;

            GameObject quad = CreateImageQuad(tex);
            quad.transform.SetParent(tablet, false);
            quad.transform.localPosition = new Vector3(-0.01f, 0.01f, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, -90f, 0f);
            quad.transform.localScale = new Vector3(0.21f, 0.28f, 1f);

            var cleaner = clip.AddComponent<BlankCleanup>();
            cleaner.Texture = tex;
            cleaner.Material = quad.GetComponent<MeshRenderer>().material;

            return clip;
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

    public class BlankCleanup : MonoBehaviour
    {
        public Texture2D Texture;
        public Material Material;

        void OnDestroy()
        {
            BookletCreator_CreateJobOverview_Patch.ClearBlank(gameObject);

            if (Texture != null)
            {
                Destroy(Texture);
                Texture = null;
            }

            if (Material != null)
            {
                Destroy(Material);
                Material = null;
            }
        }
    }
}