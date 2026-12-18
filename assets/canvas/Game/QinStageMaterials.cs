using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace QinCanvasKit
{
    [Serializable]
    public sealed class QinStageMotion
    {
        [Serializable]
        public sealed class Anchor
        {
            public string role;
            public float x, y, size, period;
            public Vector2 Center => new Vector2(x - 800, y - 450);
        }

        public string lighting, sourceSha;
        public ArtDirection direction;
        public bool aurora, reduced, snowOnlyBig;
        public int farSnow, middleSnow, nearSnow;
        public float floatPixels;
        public float snowSeconds, bigWinMultiple;
        public float normalStrength = 1;
        public float[] twist;
        public string[] symbolTracks;
        public Anchor[] anchors;

        public static QinStageMotion Load(QinStageProfile _game)
        {
            TextAsset file = Resources.Load<TextAsset>("QinStageMotion");
            if (!file) throw new InvalidOperationException("Missing QinStageMotion.json");
            QinStageMotion motion = JsonUtility.FromJson<QinStageMotion>(file.text);
            if (motion.lighting != "Unlit" && motion.lighting != "Unlight" && motion.lighting != "Light")
                throw new InvalidOperationException("Expected Light or Unlight.");
            if (!(motion.snowSeconds == 0 || motion.snowSeconds >= 1 && motion.snowSeconds <= 600) ||
                !(motion.bigWinMultiple >= 0 && motion.bigWinMultiple <= 1000000) ||
                !(motion.normalStrength >= 0 && motion.normalStrength <= 2))
                throw new InvalidOperationException("Invalid lighting, snow or win threshold.");
            if (!string.IsNullOrEmpty(motion.sourceSha) && motion.sourceSha != _game.sourceSha)
                throw new InvalidOperationException("Motion anchors belong to a different source.");
            if (motion.anchors == null || motion.twist?.Length != 10 || motion.floatPixels < 0 || motion.floatPixels > 6 ||
                motion.farSnow < 0 || motion.middleSnow < 0 || motion.nearSnow < 0 ||
                (long)motion.farSnow + motion.middleSnow + motion.nearSnow > 640)
                throw new InvalidOperationException("Invalid QinStageMotion parameters");
            if (motion.direction != null && !string.IsNullOrEmpty(motion.direction.reference))
            {
                if (motion.direction.reference != _game.sourceSha) throw new InvalidOperationException("Foreign art direction");
                motion.direction.Bind();
            }
            else motion.direction = null;
            return motion;
        }
    }

    // Shared, immutable paint for UI and particles. Only time-varying passes get
    // one private instance per game. No mutation of assets or per-tile materials.
    public sealed class QinStageMaterials : IDisposable
    {
        private const string PREFIX = "Qin/Canvas/";
        public static readonly string[] Roles = { "Canvas", "Particles", "Aurora", "Glint", "IceGlass", "Foil", "Medallion", "SurfaceLight", "NormalBake" };
        private static readonly int seconds = Shader.PropertyToID("_MotionSeconds");
        private static readonly int energy = Shader.PropertyToID("_Energy");
        private static Material canvas, particles;
        public static Material Canvas => canvas ? canvas : canvas = Require("Canvas");
        public static Material Particles => particles ? particles : particles = Require("Particles");
        public readonly Material Glint, Aurora, Glass, Foil, Medallion, Weather;
        public readonly Dictionary<string, Effect> Effects = new Dictionary<string, Effect>();

        // An ID selects a known pass and texture property. A manifest cannot load arbitrary materials.
        public sealed class Effect
        {
            public readonly Material Pass;
            public readonly QinStageSkin.Part Part;
            public readonly int Switch;
            public Effect(Material _pass, QinStageSkin.Part _part)
            {
                Pass = _pass;
                Part = _part;
                Switch = Shader.PropertyToID(_part.property + "Mode");
            }

            public string Receipt()
            {
                if (Pass.GetTexture(Part.property) != Part.texture || Pass.GetFloat(Switch) != 1)
                    throw new InvalidOperationException("Detached effect " + Part.name);
                return $"[Effect] id={Part.effectId} part={Part.id} pass={Part.shader} property={Part.property} sha={Part.sha}";
            }
        }

        public void BindEffect(QinStageSkin.Part _part)
        {
            string property;
            switch (_part.effectId)
            {
                case "shader-aurora": property = "_CurtainTex"; break;
                case "vfx-mist": property = "_MistTex"; break;
                case "vfx-snow": property = "_SnowTex"; break;
                case "vfx-spark": property = "_SparkTex"; break;
                default: throw new InvalidOperationException("Unknown effect ID " + _part.effectId);
            }
            bool sky = _part.effectId == "shader-aurora";
            Material pass = sky ? Aurora : Weather;
            if (!pass || _part.effectType != (sky ? "shader" : "vfx") || _part.shader != (sky ? "Aurora" : "Particles") ||
                property != _part.property || !pass.HasProperty(property) || !pass.HasProperty(property + "Mode") ||
                _part.texture.name != _part.name || _part.region?.Length != 4 || _part.region[2] <= 0 || _part.region[3] <= 0 ||
                string.IsNullOrEmpty(_part.id) || _part.sha?.Length != 64)
                throw new InvalidOperationException("Mismatched effect " + _part.name);
            Effect effect = new Effect(pass, _part);
            Effects.Add(_part.effectId, effect);
            pass.SetTexture(property, _part.texture);
            pass.SetFloat(effect.Switch, 1);
            // Unity UV origin is bottom left. The export's alpha bounds are top left pixels.
            pass.SetVector(property + "Rect", new Vector4((float)_part.left / _part.width, 1f - (float)_part.bottom / _part.height,
                (float)(_part.right - _part.left) / _part.width, (float)(_part.bottom - _part.top) / _part.height));
            if (sky)
                pass.SetVector("_SkyRegion", new Vector4(_part.region[0], _part.region[1], _part.region[2], _part.region[3]));
            Debug.Log(effect.Receipt());
        }
        public readonly QinStageMotion Motion;

        public static Material Require(string _name)
        {
            Material asset = Resources.Load<Material>("QinStageFx/" + _name);
            if (!asset || !asset.shader || !asset.shader.isSupported || asset.shader.name != PREFIX + _name)
                throw new InvalidOperationException("Missing or unsupported project material " + _name);
            return asset;
        }

        public QinStageMaterials(QinStageProfile _profile)
        {
            Motion = QinStageMotion.Load(_profile);
            foreach (string role in Roles) Require(role);
            Weather = new Material(Particles);
            Glint = new Material(Require("Glint"));
            if (_profile.IsPicture) Glint.SetFloat("_Sweep", 0);
            Glass = new Material(Require("IceGlass"));
            Foil = new Material(Require("Foil"));
            Medallion = new Material(Require("Medallion"));
            if (Motion.aurora) Aurora = new Material(Require("Aurora"));
            SetEnergy(Motion.reduced ? 0 : 1);
        }

        public void SetEnergy(float _amount)
        {
            Weather.SetFloat(energy, _amount);
            if (Aurora) Aurora.SetFloat(energy, _amount);
            Glint.SetFloat(energy, _amount);
            Glass.SetFloat(energy, _amount);
            Foil.SetFloat(energy, _amount);
            Medallion.SetFloat(energy, _amount);
        }

        public void Tick(float _seconds)
        {
            Weather.SetFloat(seconds, _seconds);
            if (Aurora) Aurora.SetFloat(seconds, _seconds);
            Glint.SetFloat(seconds, _seconds);
            Glass.SetFloat(seconds, _seconds);
            Foil.SetFloat(seconds, _seconds);
            Medallion.SetFloat(seconds, _seconds);
        }

        private static void Check(Material _material, string _node)
        {
            if (!_material || !_material.shader || !_material.shader.isSupported ||
                !_material.shader.name.StartsWith(PREFIX, StringComparison.Ordinal))
                throw new InvalidOperationException("Unapproved shader on " + _node);
        }

        public static string Audit(Transform _root, string _stage)
        {
            Graphic[] graphics = _root.GetComponentsInChildren<Graphic>(true);
            int draws = 0;
            foreach (Graphic graphic in graphics)
            {
                Check(graphic.material, graphic.name);
                if (!graphic.isActiveAndEnabled) continue;
                Check(graphic.materialForRendering, graphic.name);
                CanvasRenderer renderer = graphic.canvasRenderer;
                for (int index = 0; index < renderer.materialCount; index++)
                {
                    Check(renderer.GetMaterial(index), graphic.name);
                    draws++;
                }
            }
            foreach (Renderer renderer in _root.GetComponentsInChildren<Renderer>(true))
                foreach (Material material in renderer.sharedMaterials) Check(material, renderer.name);
            if (draws == 0) throw new InvalidOperationException("No UI material bindings found");
            string row = $"[Materials] stage={_stage} graphics={graphics.Length} bound={draws} default=0";
            Debug.Log(row);
            return row;
        }

        public static void Release(UnityEngine.Object _material)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(_material);
            else UnityEngine.Object.DestroyImmediate(_material);
        }

        public void Dispose()
        {
            if (Aurora) Release(Aurora);
            Release(Weather);
            Release(Glint);
            Release(Glass);
            Release(Foil);
            Release(Medallion);
        }
    }
}
