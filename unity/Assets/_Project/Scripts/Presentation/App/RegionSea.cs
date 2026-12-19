using System.Linq;
using UnityEngine;

namespace DaoTriThuc.Presentation.App
{
    public sealed partial class GameApp
    {
        const float IslandDiameter = 11.5f;
        Texture2D oceanGradient, regionShore;
        MeshRenderer seaSource;
        int shoreCount = -1;

        Texture2D OceanGradient()
        {
            if (oceanGradient) return oceanGradient;
            oceanGradient = new Texture2D(2, 64, TextureFormat.RGBA32, false);
            oceanGradient.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 64; y++)
            {
                var color = Color.Lerp(new Color32(30, 140, 200, 255), new Color32(79, 214, 210, 255), y / 63f);
                for (int x = 0; x < 2; x++) oceanGradient.SetPixel(x, y, color);
            }
            oceanGradient.Apply(false, true);
            return oceanGradient;
        }

        void DrawRegionSea(Bounds bounds)
        {
            // Boot's Sea is the same collider-free plane and material as the battle scene.
            if (!seaSource) seaSource = GameObject.Find("Sea")?.GetComponent<MeshRenderer>();
            if (!seaSource || signs.Count == 0) return;
            var plane = Instantiate(seaSource, bounds.center, Quaternion.identity, models.transform);
            plane.transform.localScale = Vector3.one * 100;
            var material = plane.sharedMaterial;
            const float span = 128;
            var origin = bounds.center - new Vector3(span / 2, 0, span / 2);
            if (shoreCount != signs.Count)
            {
                BakeRegionShore(material, origin, span);
                shoreCount = signs.Count;
            }
            var properties = new MaterialPropertyBlock();
            properties.SetTexture("_ShoreDistance", regionShore);
            properties.SetVector("_ShoreMapping", new Vector4(origin.x, origin.z, 1 / span, 1 / span));
            properties.SetFloat("_FoamWidth", 1.45f);
            properties.SetFloat("_RippleStrength", .7f);
            plane.SetPropertyBlock(properties);

            var boat = Stage?.Prefabs?.FirstOrDefault(p => p && p.name == "PF_Prop_LandingBoat");
            if (!boat) return;
            var random = new System.Random(436);
            for (int i = 0; i < 3; i++)
            {
                var position = bounds.center + new Vector3((i == 1 ? -1 : 1) * (bounds.extents.x + 1.5f),
                    .03f, (i - 1) * bounds.extents.z * .82f);
                var prop = Instantiate(boat, position, Quaternion.Euler(0, random.Next(360), 0), models.transform);
                prop.transform.localScale *= .48f;
                foreach (var collider in prop.GetComponentsInChildren<Collider>()) collider.enabled = false;
            }
        }

        // Stamp the original linear R8 shoreline at each miniature's scale. The nearest
        // coast wins where tiles overlap. Reuse the result across four-second polls.
        void BakeRegionShore(Material material, Vector3 origin, float span)
        {
            const int size = 768;
            if (!regionShore)
                regionShore = new Texture2D(size, size, TextureFormat.R8, false, true)
                    { wrapMode = TextureWrapMode.Clamp };
            var source = (Texture2D)material.GetTexture("_ShoreDistance");
            var mapping = material.GetVector("_ShoreMapping");
            var pixels = regionShore.GetRawTextureData<byte>();
            var tile = source.GetRawTextureData<byte>();
            // Vary offshore depth with long, broken swells. Fade to deep water at
            // the atlas edge so clamped sampling never stretches a crest.
            for (int z = 0; z < size; z++)
            for (int x = 0; x < size; x++)
            {
                float swell = Mathf.PerlinNoise(x * .014f, z * .028f);
                float wave = Mathf.PerlinNoise(x * .055f, z * .28f + swell);
                float depth = 100 + 45 * swell + 36 * wave;
                int border = Mathf.Min(Mathf.Min(x, z), Mathf.Min(size - 1 - x, size - 1 - z));
                pixels[z * size + x] = (byte)Mathf.Lerp(180, depth, border / 88f);
            }
            foreach (var sign in signs)
            {
                float scale = sign.Model.localScale.x;
                var start = sign.Origin - origin + new Vector3(mapping.x, 0, mapping.y) * scale;
                float stepX = span * mapping.z / (size * scale);
                float stepZ = span * mapping.w / (size * scale);
                float left = start.x * size / span - .5f;
                float bottom = start.z * size / span - .5f;
                int xMin = Mathf.Max(0, Mathf.CeilToInt(left));
                int zMin = Mathf.Max(0, Mathf.CeilToInt(bottom));
                int xMax = Mathf.Min(size, Mathf.CeilToInt(left + 1 / stepX));
                int zMax = Mathf.Min(size, Mathf.CeilToInt(bottom + 1 / stepZ));
                for (int z = zMin; z < zMax; z++)
                {
                    int row = Mathf.Min(source.height - 1, (int)((z - bottom) * stepZ * source.height));
                    for (int x = xMin; x < xMax; x++)
                    {
                        int col = Mathf.Min(source.width - 1, (int)((x - left) * stepX * source.width));
                        int index = z * size + x;
                        // Shift the foam crest slightly seaward of the sand.
                        int value = Mathf.Max(0, tile[row * source.width + col] - 9);
                        if (value < pixels[index]) pixels[index] = (byte)value;
                    }
                }
            }
            regionShore.Apply(false);
        }
    }
}
