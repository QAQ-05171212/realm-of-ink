using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RealmOfInk.Combat.Integration
{
    sealed class NightLens : MonoBehaviour
    {
        VolumeProfile profile;
        UniversalAdditionalCameraData lens;
        AntialiasingMode oldAA;
        bool oldPost;

        public static void Install(Camera view,Transform plaza)
        {
            var settings=plaza.gameObject.AddComponent<NightLens>();
            var lens=settings.lens=view.GetUniversalAdditionalCameraData();
            settings.oldAA=lens.antialiasing;
            settings.oldPost=lens.renderPostProcessing;
            lens.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            lens.renderPostProcessing=true;
            var volume=plaza.gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=10;
            var profile=settings.profile=ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile=profile;
            var bloom=profile.Add<Bloom>();
            bloom.threshold.Override(.72f);
            bloom.intensity.Override(.67f);
            bloom.scatter.Override(.68f);
            var vignette=profile.Add<Vignette>();
            vignette.intensity.Override(.2f);
            vignette.smoothness.Override(.42f);
            var color=profile.Add<ColorAdjustments>();
            color.contrast.Override(3);
            color.postExposure.Override(.18f);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        }

        void OnDisable()
        {
            if(!lens) return;
            lens.antialiasing=oldAA;
            lens.renderPostProcessing=oldPost;
        }

        void OnDestroy()
        {
            if(!profile) return;
            foreach(var effect in profile.components) Destroy(effect);
            Destroy(profile);
        }
    }
}
