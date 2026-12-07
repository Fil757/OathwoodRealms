using System;
using UnityEngine;

namespace TCG
{
    [Serializable]
    public sealed class CutInTaunt
    {
        [TextArea(2, 5)] public string text;
        public AudioClip voice;
    }

    [CreateAssetMenu(menuName = "TCG/Character Cut-in/Character")]
    public sealed class CharacterCutIn : ScriptableObject
    {
        public bool enabled = true;
        public Sprite illustration;
        public Sprite[] alternatives;
        public string displayName;
        public CutInTaunt[] taunts;
        public bool sequentialTaunts;
        public Color primary = new Color(1, 0.73f, 0.29f), secondary = new Color(0.75f, 0.36f, 0.08f);
        [Min(0.01f)] public float scale = 1;
        public Vector2 offset;
        public bool mirror, overrideAnchors, overridePivot, overrideSize;
        public Vector2 size = new Vector2(560, 740);
        public Vector2 anchor = new Vector2(0.77f, 0.28f), pivot = new Vector2(0.5f, 0.5f);
        public bool overrideTiming, overrideMotion, overrideText, overrideEffects, overrideAudio;
        public CutInTiming timing = new CutInTiming();
        public CutInMotion motion = new CutInMotion();
        public CutInTypography text = new CutInTypography();
        public CutInEffects effects = new CutInEffects();
        public CutInAudio audio = new CutInAudio();

        public void InheritDefaults()
        {
            overrideTiming = overrideMotion = overrideText = overrideEffects = overrideAudio = false;
            overrideAnchors = overridePivot = overrideSize = mirror = false;
            scale = 1; offset = Vector2.zero;
        }
    }
}
