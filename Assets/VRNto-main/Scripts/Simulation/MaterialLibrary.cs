using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public static class MaterialLibrary
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        static Material FromResources(string resPath, string shaderName)
        {
            if (cache.TryGetValue(resPath, out var m) && m != null) return m;
            var asset = Resources.Load<Material>(resPath);
            if (asset != null) m = new Material(asset);
            else
            {
                var sh = Shader.Find(shaderName);
                m = sh != null ? new Material(sh) : null;
            }
            cache[resPath] = m;
            return m;
        }

        public static Material Particle()
        {
            var m = FromResources("NTO/NTO_Particle", "NTO/RadiationParticle");
            if (m != null) m.enableInstancing = true;
            return m;
        }

        public static Material Outline() => FromResources("NTO/NTO_Outline", "NTO/Outline");

        public static Material NewZone(Color c)
        {
            var src = FromResources("NTO/NTO_Zone", "NTO/ZoneVolume");
            if (src == null) return null;
            var m = new Material(src);
            m.SetColor("_BaseColor", c);
            return m;
        }

        public static Material NewGlow(Color c, float intensity)
        {
            var src = FromResources("NTO/NTO_Glow", "NTO/AdditiveGlow");
            if (src == null) return null;
            var m = new Material(src);
            m.SetColor("_GlowColor", c);
            m.SetFloat("_Intensity", intensity);
            return m;
        }

        static Shader litShader;

        public static Material Lit(string key, Color baseColor, float metallic = 0.2f, float smoothness = 0.4f,
                                   Color? emission = null)
        {
            string k = "lit_" + key;
            if (cache.TryGetValue(k, out var m) && m != null) return m;

            if (litShader == null)
                litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
            m = new Material(litShader) { name = key };
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", emission.Value);
            }
            cache[k] = m;
            return m;
        }

        public static class Palette
        {
            public static readonly Color Concrete = new Color(0.62f, 0.60f, 0.56f);
            public static readonly Color Lead = new Color(0.30f, 0.32f, 0.36f);
            public static readonly Color Steel = new Color(0.55f, 0.58f, 0.62f);
            public static readonly Color Hazard = new Color(0.95f, 0.72f, 0.10f);
            public static readonly Color Mirror = new Color(0.85f, 0.92f, 1f);
            public static readonly Color MagnetRed = new Color(0.80f, 0.18f, 0.16f);
            public static readonly Color MagnetBlue = new Color(0.18f, 0.36f, 0.85f);
            public static readonly Color Graphite = new Color(0.18f, 0.18f, 0.20f);
            public static readonly Color Floor = new Color(0.20f, 0.22f, 0.25f);
            public static readonly Color Emitter = new Color(0.25f, 0.27f, 0.30f);
        }
    }
}
