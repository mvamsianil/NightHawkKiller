using NightHawkKiller.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightHawkKiller.Gameplay
{
    /// <summary>Turns the graphics setting into sharpness, smooth edges and shadows.</summary>
    public static class PictureQuality
    {
        private const float MenuShadowDistance = 16f;

        private static UniversalRenderPipelineAsset _pipeline;
        private static float _scale, _shadowDistance;
        private static int _samples;

        /// <summary>The home page is one small scene, so it can afford a better picture than a whole maze.</summary>
        public static void Apply(GraphicsLevel level, bool menu, Light sun)
        {
            if (_pipeline == null)
            {
                _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (_pipeline == null) return;
                (_scale, _samples, _shadowDistance) = (_pipeline.renderScale, _pipeline.msaaSampleCount, _pipeline.shadowDistance);
            }
            bool low = level == GraphicsLevel.Low;
            _pipeline.renderScale = menu ? (low ? 0.75f : 1f) : low ? 0.6f : level == GraphicsLevel.High ? 1f : 0.8f;
            _pipeline.msaaSampleCount = low ? 1 : menu ? 4 : level == GraphicsLevel.High ? 2 : 1;
            _pipeline.shadowDistance = menu ? MenuShadowDistance : _shadowDistance;
            sun.shadows = low ? LightShadows.None : LightShadows.Hard;
        }

        /// <summary>Puts the project's own settings back, because in the Editor they outlive the game.</summary>
        public static void Restore()
        {
            if (_pipeline == null) return;
            (_pipeline.renderScale, _pipeline.msaaSampleCount, _pipeline.shadowDistance) = (_scale, _samples, _shadowDistance);
            _pipeline = null;
        }
    }
}
